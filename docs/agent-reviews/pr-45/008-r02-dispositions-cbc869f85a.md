<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r02-dispositions-cbc869f85a part=1/1 sha256=cbc869f85a1faa4af5b25ef172478b21e6054133fd25b81031507822de8f68fd -->
### Claude — finding dispositions — round 2

Candidate after corrections: `756d5a0cbc5c44176ead7b4418ae7b80fc776d3c`

- **R2-F1** — `fixed` — commits: `2dc7c88e`
  Placement prediction restored in FloorProbe (Route and Shift); s17-placement-open refuses the order the game would place on the thin surface and flies the 0.5 m order, passing in s17-r2a and s17-r2b on both stacks.
- **R2-F2** — `fixed` — commits: `441176f658`
  The pilot-on sill reaches the offered limit out of combat with the pilot on and checks its preconditions; one order, no recheck refusal, on both stacks in s17-r2a.
- **R2-F3** — `fixed` — commits: `2dc7c88e`
  Cost and before-and-after cap counts published (FREEZE-2 'R44's cost'); the recheck property covers accepted planned courses (HeadroomSamplingTests). The original refusal's site could not be recovered from its record; no refusal recurred in any sill run since.
- **R2-F4** — `fixed` — commits: `441176f658`
  AttackComparison requires a complete Flight-disabled walker reference, the enemy under the game's pointer for every click and a positive comparison (offline tests); 'open' and 'grounded' pass against the walker in s17-r2a.
- **R2-F5** — `fixed` — commits: `441176f658`, `2dc7c88e`
  The 3D end distance no longer adds the carrier height twice; per-direction start, radius, end flat and 3D, rise, command, move spent, casts and stored path are published for s17-r2a.
- **R2-F6** — `fixed` — commits: `2dc7c88e`, `80a3eb79`
  Player-pointer clicks and walker controls in the cells; five-foot step passes on Flight alone (Call of the Wild not shown, one attempt left); attack moving and weapon blocked after two attempts (the game's cutscene mode about 24 frames after the click, unexplained); attack spent blocked (its spending orders stopped at the explicit preview's first click, a harness fault); indoor enemy click passes through the player's pointer on both stacks.
- **R2-F7** — `fixed` — commits: `2dc7c88e`, `97396fc5`
  The pending sample clicks on a frame drawing the searching cue within 0.4 s of an allowed offer and records cues, timing, held-counter delta, terms, orders and debit. s17-r2a (Flight alone): a lost confirmation, fixed in 97396fc (MaxAskAgain). s17-r2c (Flight alone): not held (the moving owner had ended), searched, terms shown again, carried out on the confirmation at the quote. Settling 7 frames / 0.30 s on both stacks. Call of the Wild: no searching cue (not shown). A held click for a live owner: offline tests only.
- **R2-F8** — `fixed` — commits: `2dc7c88e`, `80a3eb79`
  Pointer readings separated from direct controls; the arch turn records selection and turn at the click and passes on both stacks, Wings and spell, in s17-r2c after the passage lead fix; gather exit and orders lockout blocked with their records.
- **R2-F9** — `fixed` — commits: `2dc7c88e`
  Launch failures diagnosed to the copy's steam_api64.dll failing to load before the harness (Flight alone only); the lost Ctrl climb traced to the party AI's command recovering the destination input, which no longer happens; real-time passes on both stacks in s17-r2a and s17-r2b.
- **R2-F10** — `fixed` — commits: `2dc7c88e`
  Knock-out requires combat at and after the hit, damage and alive-unconscious; the held second click requires a held landing, Stop short of the point and a distinct second move (4 of 4 in s17-r2a). Knock-out in combat and the fallen wing hit are blocked after two attempts with their readings.
- **R2-F11** — `fixed` — commits: `2dc7c88e`, `79885faa`
  Cells without a reading listed with their missing preconditions; reversal verdicts by run with the failing rule and values; the stale pilot-off handoff rule corrected with its offline re-read; the Wings inTime rule's failure diagnosed and kept.
- **R2-F12** — `fixed` — commits: `756d5a0c`
  FREEZE-2 'The private handoff (R2-F12)': the handoff and the shorter practice sheet by bytes and SHA-256, the sections the handoff holds (R29 and Q4 at the top, status per item, R44-R46 in four lines, blocks and dispositions with commits, the frozen package hash) and every R50 disposition with its reason.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 835 behaviour, 7 build-input and 111 runtime-lab self-tests on 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c. |
| Guarded native blocks through the lab batch (scripts/runtime), both stacks: s17-r2a, s17-r2b, s17-r2c | no | fail | about 6 h in all (2026-12-26 04:30 to 10:10 UTC) | On 2dc7c88e, 97396fc5 and 80a3eb79; per-scenario results, run IDs and diagnoses in docs/evidence/s17/FREEZE-2.md. Scenarios still failing and cells blocked are listed there. Copy restored and the protected inventory unchanged after every run; no physical input. Not run on 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c (a lab rule, comments and documents since 80a3eb79). |
| Offline re-read of retained records under the corrected handoff rule (Get-DirectMovementProblems, read-only) | no | pass | under 1 min | The four pilot-off spell runs of s17-r2b and s17-r2c report no problem; the two Wings runs of s17-r2c still fail the inTime rule (kept). |
| Test-NativePreflight.ps1, both stacks, before each block | no | pass | under 1 min | No-launch preflight; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
