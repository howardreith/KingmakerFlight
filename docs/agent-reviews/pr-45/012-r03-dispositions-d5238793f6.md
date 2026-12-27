<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r03-dispositions-d5238793f6 part=1/1 sha256=d5238793f68a5510f0dc251a3ea1579b406abffa9c5424af4cf058f7335edaaf -->
### Claude — finding dispositions — round 3

Candidate after corrections: `c5f849179e5d6d0c47402036d848f2b987386cc5`

- **R3-F1** — `fixed` — commits: `ae5e5f68`
  HeldOffer.Take returns the press's snapshot once, before route data or the draw change; FlightAim uses it for the approved terms and the trace (no later read of the mutable timestamp); HeldOfferTests drive a refusal and an allowed redraw in the press's frame and both sides of the window.
- **R3-F2** — `fixed` — commits: `ae5e5f68`
  The inTime climbing return is judged paid <= quote + 0.001 again (its negative self-test a 0.01 m overcharge); the 0.08 m level reversal within StoppingAllowance is accepted and 0.2 m is rejected; CONTROLS limits Q4 to a level order.
- **R3-F3** — `fixed` — commits: `ae5e5f68`
  s17-walker-stop-open no longer requires a flight source; Get-WalkerStopProblems needs the player's ground click, arrival, a nearly straight walked path and the charge over that path, with fixtures rejecting off-screen input, a unit click, non-arrival, a bent route and no overrun. The native control stays blocked after two attempts.
- **R3-F4** — `fixed` — commits: `ae5e5f68`
  New-RunJournal checks the paths and writes the journal before New-RunDirectories creates them; Complete-UnstagedRun issues the checked receipt; fake-lab tests fail profile and backup creation after the evidence folder (receipt written, journal removed), keep the journal for a launch record or a staged copy, and refuse an existing folder before any journal.
- **R3-F5** — `fixed` — commits: `1a7cf7a8`
  The pilot-on sill requires the flight source Flight holds at the turn and reads source, pilot, height, turn and movement again at the order; s17-r4a passes on both stacks with BuffWingsDraconicRed observed at the order.
- **R3-F6** — `fixed` — commits: `c5f84917`
  FREEZE-2 gives the full inTime ledger for both stacks (approval balance, handoff frames and command, first displacement and debit, settlement components, final balance, residual), withdraws the slant term, and diagnoses late and untaken drift and debit separately from Q4; residuals and the outward step's cause are kept as unresolved.
- **R2-F3** — `fixed` — commits: `f600a1b3`
  The planned-course property plans each refused order with CoursePlanner.Plan over the caps at their stations and flies its stages (descent in place, ReachBy glide, climb back) for a near-end step and a mid-route step, with no recheck stop; the unsupported before counts are withdrawn and the measured after count is bound to its run.
- **R2-F4** — `fixed` — commits: `1a7cf7a8`
  A walker reference needs a witnessed click, the enemy out of reach and its own command of the intended spell at the intended enemy; compared clicks need witnessed input, range and even coverage per direction; tests cover a missing, wrong or unwitnessed walker command, duplicates, range and a wrong flyer command; s17-r4a passes on both stacks with the intended command in every walker direction.
- **R2-F5** — `fixed` — commits: `1a7cf7a8`, `c5f84917`
  FREEZE-2 publishes every row of both repeat records with full kept path strings and lists what was not recorded; the record now keeps the hover path, every path point, the pointer's world point, action, movement and turn; s17-r4a shows the CotW 12 m is read from an ended turn and the displayed path ends at the approach radius from the hovered enemy.
- **R2-F6** — `fixed` — commits: `1a7cf7a8`, `c5f84917`
  QualifyRules.StepShown and StepCastsAsTheWalker require both controls' state, reach and one intended cast each (zero against zero rejected), tested offline; the walker controls for moving and spent are published and neither failure is attributed to Flight; the r2c Flight-alone step reading is not shown under the corrected rule; the CotW step keeps its one attempt, not run because it needs a scenario that does not repeat exhausted cells.
- **R2-F7** — `fixed` — commits: `f600a1b3`
  The pending sample times from the final input to the first allowed offer drawn after it, records owner and last allowed price at the press, and branches on the first click's actual outcome under the approval rule; a Core sequence test drives the held press through snapshot, approval, equal, better, worse, changed terms, edits, expiry and a refusal in the press's frame; s17-r4a on both stacks: no live owner at the press, asked again and carried out at the quote; the live-owner case is blocked after the corrected cell's second attempt.
- **R2-F8** — `fixed` — commits: `1a7cf7a8`, `c5f84917`
  The arch no longer selects through the lab; it credits the game's own or the pointer's selection and a pointer click with selection and turn read at the press (QualifyRules.ArchPlayerInput, tested); the five earlier credited passes are reclassified not shown by their recorded branch; s17-r4a has one player's reading (CotW spell, pass); the lockout's verdict needs the pointer selection and its clicks are labelled direct controls.
- **R2-F9** — `fixed` — commits: `c5f84917`
  FREEZE-2 records the launch disparity as an unexplained, bounded infrastructure limitation (no change to copy or guard permitted) and the Ctrl-climb cause as a hypothesis not reproduced in two controlled blocks, with no third attempt.
- **R2-F10** — `fixed` — commits: `1a7cf7a8`
  The decisive hit records frame, combat and stage and the knock-out is judged there; the held second click needs a live landing hold of the identified first move in the Stop's frame (Flight's HeldPassagesNow) and the second move's own progress; QualifyRules tests the review's negative cases; earlier passes are reclassified; s17-r4a passes on both stacks with those witnesses.
- **R2-F11** — `fixed` — commits: `c5f84917`
  FREEZE-2 reconciles 137/109 (45/46/46) run by run with the extra s15-direct-open failure, corrects Q4 to 16 of 24 and the price-gap direction, and fills both moving-climb rows with heights and charges under the corrected rule.
- **R2-F12** — `fixed` — commits: `c5f84917`
  FREEZE-2's private handoff section is regenerated from the files: digests, the sections held, the practice sheet's seven checks by title with their reason, action and expected result, and every R50 disposition with its reason, including R32's several-point cell and R43's party-AI course cell.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 843 behaviour, 7 build-input and 113 runtime-lab self-tests on c5f849179e5d6d0c47402036d848f2b987386cc5. |
| Guarded native block s17-r4a through the lab batch (scripts/runtime), both stacks | no | fail | about 45 min (2026-12-26 11:38 to 12:20 UTC) | On f600a1b3: 10 runs, no launch failure; passage turn and attack repeat pass on both stacks; arch one pass and three not shown; Wings turn not shown (pending) with the inTime and untaken verdict failures as diagnosed. Copy restored, no leak and the reservation released after every run. Not run on c5f849179e5d6d0c47402036d848f2b987386cc5 (documents only since f600a1b3). |
| Read-only re-reading of retained records (four agents; extraction scripts kept privately) | no | pass | about 15 min | Batch lists and runtime-result records of the three passes and blocks s17-r2a to s17-r2c; nothing re-run or changed; findings and run IDs in FREEZE-2. |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on f600a1b3; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
