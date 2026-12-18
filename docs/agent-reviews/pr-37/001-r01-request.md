<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r01-request part=1/1 sha256=62832e2fa288b9333eafdde7c7a5dc42fca9df0bea9c5b70d2e2c34a048e44fb -->
### Claude — review request — round 1 — candidate `a1f73b7885`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r01-4b3577` |
| Checkpoint | `final` (final) |
| Candidate H | `a1f73b788525a7599866a8bf00ca173372bf085e` |
| Target B (`claude/flight-s13-spell`) | `8c8ec760dec27989367629fb58685555c5be5d50` |
| Merge base M | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Mission | `b-control` sha256 `689b740098` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Stage B, first submission. Tested source 63674217ccf03ec4af84a19723a704a1ec1ca7ea (product DLL 32ccb522, harness e5ce8a1c); the head adds only Stage B's two cast records as gate fixtures and the documents (product and harness unchanged).

B1: a live Fly effect recognized as in Stage A (the stack's verified buff applied by that spell's own ability; Mass Fly, Overland Flight, copies and injected buffs excluded) is a flight source bound to its exact instance (FlightSourceRegistry.ActiveSources, IsActive). The Wings validators are unchanged. Generic commands keep the Wings first exactly as before (the pilot's SourceChoice among Wings), otherwise the Fly effect with the most time left; the recipient's Fly command runs inside WithPreferred(effect) and takes off on that effect or not at all; the chosen source is in the flight's status and the command's tooltip.
B2: the recipient's command is drawn at run time by a UnitUISettings.GetSlot postfix in the first empty slot, never stored (SetSlot prefix keeps an empty slot; drags refused), so nothing of Flight's is saved; spell icon, tooltip with next order, price or refusal and time left; lit only airborne on that effect; landing never ends the spell, refreshes its clock or spends a slot.
B3: airborne on the spell BaseSpeedMps is 60 ft (6.096 m/s), or 40 ft with medium/heavy armor or load (once), overload refuses takeoff; the spell's rates (pilot off H+2V / H+V/2; pilot on max(H,V)+V / max(H,V/2)) price height keys, aimed orders, the 0.5 m takeoff and voluntary landing; the Wings keep their prices (s07/s08 regressions).
B4: the pilot's Fly check combines Dex, signed armor/load penalty, size, Good +4 and half the live effect's CL; natively the pilot shows Fly +8 under CL 5 (Medium, Dex +2); CL 6's +9 is offline.
B5: native, both stacks (s13-spell-cast 13/13, s13-fly-play-open 11/11, s13-fly-budget-open and -pilot-open 14/14 each) as in docs/evidence/s13/STAGE-B.md: command shown on the recipient only and never stored; takeoff and landing through it; generic ascend on the spell; Wings beside Fly; a second independent spell flyer and an airborne cast; turn-based 60/40 ft, height keys at the spell's rates, exact and 10 cm-short orders at 60 and 40 ft, fresh 3 s moves, 40 ft under a medium load, landing for half the drop with the spell going on, a second takeoff; pilot off and on. Observation: Call of the Wild's own FlyBuff raises ground speed out of combat from 30 to 40 ft (recorded; the landing check compares with the speed just before takeoff).
B6: s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open pass on both stacks; offline 639/7/87 including Stage A's checks.

Self-review: inspected the product diff (source choice, preferred-source scope, instance binding, the bar postfixes, speed postfix scope, priced takeoff/landing) against B1-B4; found and fixed during qualification: the altitude call priced height metre for metre (product), the recruit's bar and the landing speed reference (harness); the cast check's change required Stage B's own cast fixtures. Limits: no physical input; the controller and the destination previews with Fly were not exercised natively (their quotes use the same source-aware path); CL 6 +9 offline only.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 639 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on a1f73b788525a7599866a8bf00ca173372bf085e. |
| Invoke-NativeGate.ps1 s13-spell-cast, s13-fly-play-open, s13-fly-budget-open, s13-fly-budget-pilot-open, both stacks | no | pass | about 25 min | 63674217ccf03ec4af84a19723a704a1ec1ca7ea. Injected game operations and inputs; physical input not observed. |
| Invoke-NativeGate.ps1 s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open, both stacks | no | pass | about 15 min | 63674217ccf03ec4af84a19723a704a1ec1ca7ea. |

**Evidence delta (new since the previous review):**
- `observation` docs/evidence/s13/STAGE-B.md — Native results of Stage B on both stacks with run IDs, measurements and failures kept.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-B.md
- docs/evidence/s13/STAGE-B.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md
- src/KingmakerFlight/Native/FlightSourceRegistry.cs
- src/KingmakerFlight/Native/FlyActionBar.cs
- src/KingmakerFlight/Core/FlightRates.cs
- src/KingmakerFlight/Core/FlyAction.cs
- tools/RuntimeHarness/FlyBudgetScenario.cs
- tools/RuntimeHarness/FlyPlayScenario.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
