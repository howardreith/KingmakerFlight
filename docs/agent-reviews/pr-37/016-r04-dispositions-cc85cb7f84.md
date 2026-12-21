<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r04-dispositions-cc85cb7f84 part=1/1 sha256=cc85cb7f843861c4811727e5e19e1259b60e63198f98427b764389a3960b0a2e -->
### Claude — finding dispositions — round 4

Candidate after corrections: `c09fcfcd87b477d65121717d8ec9627a5cd1bb59`

- **R1-F9** — `fixed` — commits: `d1d2d408fc`, `c09fcfcd87`
  Verdict: the cast and every cycle effect live (active, unsuppressed, time left, caster and instance non-empty) and compared with the cast; the takeoff, landing and second-takeoff clicks name the recipient (record.actor). Negatives through Get-RunVerdict: a suppressed repeat effect, zero time left, an inactive original cast, an empty caster matching throughout, a second takeoff or landing clicked for another actor; plus earlier rounds'. Round-5 fixtures of both stacks.
- **R4-F1** — `fixed` — commits: `d1d2d408fc`, `c09fcfcd87`
  The full Stage B set on one build, both stacks: s13-fly-budget-pilot-open, s13-fly-budget-open, s13-fly-play-open, s07-travel-open, s13-spell-cast, s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open, and s13-fly-unrequested-open on Call of the Wild: all pass, with hashes, run IDs and restoration in STAGE-B.md/json. The Wings residual: STAGE-B.md gives the quote (7.069 m route + 1 m climb + 1.524 m bend = 9.593 m), walk, Flight debit of the climb's extra, bend fee, total and residual for both failing runs, the 0.1 m HoldbackMetres allowance (ProgressCharge, unchanged in Sprint 13, every commit touching it in main) and all 18 post-472aae5 walks; the 20261214 attribution (4bac986, before 472aae5) is withdrawn.
- **R4-F2** — `fixed` — commits: `d1d2d408fc`
  MixedSourceTurn ends the turn it inherits and runs in a fresh turn begun airborne on the unrestricted spell: start threshold 18.288 m and speed 6.096 m/s checked (both stacks), then the Wings after landing judged at the turn's own threshold. Negatives: a start at 9.144 m, a reused turn.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 648 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on c09fcfcd87b477d65121717d8ec9627a5cd1bb59. |
| Invoke-NativeGate.ps1 every Stage B scenario and regression on both stacks (s13-fly-budget-pilot-open, s13-fly-budget-open, s13-fly-play-open, s07-travel-open, s13-spell-cast, s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open; s13-fly-unrequested-open on Call of the Wild) | no | pass | about 75 min | d1d2d408fccf6291701f25f3d3976692eb881981. Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed, speed and Wings grants. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
