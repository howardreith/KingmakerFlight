<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r01-dispositions-ed022877d7 part=1/1 sha256=ed022877d78e4f97a56f69a60295eb11f499d15de505fcf700e066f924a56091 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `959b8d0fa9f43807d7ab2ee8c414df19085dbea7`

- **R1-F1** — `fixed` — commits: `959b8d0fa9`
  docs/evidence/final/README.md K1: the qualified selection is withheld; the composite is experimental practice material only; draft graph with each draft's last reviewed head, remote tip, controller state and unreviewed commits; the integration account (S22 branched at S21's last reviewed 5cc09462; d5df8460/24bbb265 first reviewed here). PLAYTEST-CANDIDATE.md Owner decisions: integration is the owner's; fallback is the released 0.1.6.
- **R1-F2** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST-CANDIDATE.md Owner decisions: the 0.1.5/0.1.6 conflict is exposed, the candidate keeps 0.1.6 per the owner's launch instruction, version compliance is not claimed, and a distinct version before any installation is listed as the owner's decision. No downgrade or release action.
- **R1-F3** — `fixed` — commits: `94dda59013`
  FlightPilot.ConfirmationWaiting and ClimbConfirmations.Waiting; unit test AnOfferWaitsOnlyWithinItsWindowAndUntilItIsUsed; final-confirm-open key/panel empty cells fail on the old product (final-r1b 20261231T034155Z, 034401Z) and pass on 94dda590 and later (final-r1c, final-r1d, final-r2 041835Z, 042045Z); Stop and lock controls pass throughout.
- **R1-F4** — `fixed` — commits: `58304fbc62`, `3ed9ca9b8d`
  FlightAim.ControlLoss: CutsceneLock held or within two frames of OnRun. final-lock-open (empty, lock, release) and final-confirm-open key lock on both stacks; discriminating: final-r1c (F3 only) emptyIgnored 2, final-r1d emptyIgnored 0; 3ed9ca9b requires 0; final-r2 042313Z, 042427Z pass. README 'Old result, discriminating builds and new result'.
- **R1-F5** — `fixed` — commits: `959b8d0fa9`
  docs/evidence/final/LEDGER.md: 296 attempts across final-1..final-r2e with launch result, run ID, outcome, reservation, commit, DLL, writer, the skipped final-1 reader and the 14 pre-launch refusals. RECEIPTS.md: the no-result launch 20261231T003209Z's own transaction (exit, cause, restoration, release) and the refusals' recovery records. records/: 281 sanitized per-run records including final-1..3 (Take 200019Z and its second attempt 213420Z).
- **R1-F6** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST coverage, same product both stacks: s02 Grease membership grounded/airborne/after landing; s16-orders sharp turn priced, rolled and logged once, failed turn spends nothing and is refused with alternatives (its real-time lockout cell retained); s15-turn-wings-pilot measured prices, redirect, moving voluntary landing; s16-passage-turn quoted charge, Stop, redirect, unaffordable refusal; s09 pad edges/supersede: short Land refused, moving Land ascending/descending, refused moving Land keeps the glide, miss/edit/Stop. r01-throne-crossing's chandelier refusal is open with its next probe; s02's cost cells marked stale.
- **R1-F7** — `fixed` — commits: `959b8d0fa9`
  Coverage 'Saves' and 'Continuity' rows: save-motion refusals while climbing/travelling/descending/landing then accepted at rest; walking save writer->reader (final-r2d) with no Flight record; save-fight (game's combat prohibition) and Mass Fly (harness request, labelled) pairs; s12 Flight removed and returned; s13 learned Fly cold read; s13 Fly in the air cold read; CotW removed and returned with Fly in the air; exit hover; lifecycle disable vs knock-out (unshown). Not delivered: Overland across save/load and death in the air, with the next probe.
- **R1-F8** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST Saves and Recovery; CONTROLS recovery steps: refusal only while a Flight-held flyer moves, ground walks save normally, a hover resumes only with a valid source and placement, otherwise loads grounded; candidate-only learned spells need their defining build and cannot be rolled back to 0.1.6; disabling clears queued wing-hit landings and the cross-mode lockout, a failure this turn stays.
- **R1-F9** — `fixed` — commits: `abe095b98e`, `959b8d0fa9`
  README Performance: per window and stack frames, frame mean/p95, gen-0, heap change, Flight ms and bytes per frame and largest systems; flying work 2 orders, 21.5/22.3 m, 1 route per order; hover repeats none; quote cost; after disable only FlightHost's controller tick (0.010 ms). Earlier flying windows withdrawn (re-ordering every ~0.3 s), with the harness correction.
- **R1-F10** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST Retained failures: spent pair per stack and actor with values (k2 FA walker 0.1078 m, CotW flyer 0.1039 m; r2 both pass; spell variant overshoot); obstructed target separate; reversals credited to s20-passage within its scope; gather exit credited with its teardown failure visible; formation reproduction (setup, step, expected, actual with the passage planner's recorded decision, passing neighbours, next probe) identical in seven runs.
- **R1-F11** — `fixed` — commits: `f694f5c951`, `d132b716bf`
  CombatPractice calm end (nothing moving, no leg/aim/commit/descent/release/Wings/gamepad), ready and clear required separately, setup balance 1 m +/- 0.05, Get-PracticeProblems re-judges the record; negative controls in Test-RuntimeLab. d132b716 waits for the takeoff to settle (final-r2d failure kept); final-r2e passes both stacks.
- **R1-F12** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST guarded sequence from clean d132b716: Test.ps1, Test-NativePreflight -WhatIf per stack, Build.ps1 DLL check, then each session; identities table (source, DLL 8adb27a0, harness 4af2f3ff, fixture, run-time loader separate from compile pins, game, provider) matching the final-r2e rehearsal records; stop on mismatch, no -OwnerSnapshot.
- **R1-F13** — `fixed` — commits: `959b8d0fa9`
  PLAYTEST sessions by real area and timer (Irovetti hall then Jamandi throne room; Nettles Crossing fight), the setup's 1.0 m charge, repositioning ~4 m before the out-of-range click with both legal outcomes, climbs costing twice the rise, the 5 m height demonstrated by s19-height, the AI's refused attacks lab-only, owner-only observations named.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | 309 s | Offline gate on 959b8d0f: 961 / 7 / 123 (evidence test#ee23aed1c6). The same gate passed on each block's exact commit (961 / 7 / 123): 3ed9ca9b, abe095b9, cde54100, a2b77088, d132b716. |
| final-r1b/r1c/r1d discriminating blocks: final-confirm-open and final-lock-open, Flight alone and -WithMods CallOfTheWild | yes | pass | about 50 min | Old product fails key/panel empty (old result); F3 alone passes but ignores the lock's interrupts; F3+F4 passes with emptyIgnored 0. The lock is driven through the game's own CommandLockControls.Run on a constructed cutscene player, not a campaign cutscene. |
| battery final-r2 on 3ed9ca9b (115 scheduled runs, both stacks) through the guarded native gate | no | fail | about 5 h | 112 launched, 3 readers refused before launch (writers failed). Every FINAL cell passes; each other failure is retained with its history or was a harness fault corrected in a later block. Reservation released and owner digest unchanged on every launched run. |
| follow-up blocks final-r2b (abe095b9, 27), final-r2c (cde54100, 6), final-r2d (a2b77088, 8), final-r2e (d132b716, 4) | no | pass | about 2 h | Same product DLL. After each correction the corrected cell passes on both stacks; the failed attempts are kept in the ledger. r01-throne-crossing's chandelier refusal remains open (both attempts used). |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
