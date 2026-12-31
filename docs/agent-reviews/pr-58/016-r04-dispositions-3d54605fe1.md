<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r04-dispositions-3d54605fe1 part=1/1 sha256=3d54605fe15a9af040d1105c787aabc03865f9e2906396c441b08610a872cc68 -->
### Claude — finding dispositions — round 4

Candidate after corrections: `580bec0d10dfe61a56a08ff04322064fc78a453d`

- **R1-F7** — `fixed` — commits: `580bec0d10`
  PLAYTEST knock-out bullet: walk never began (stepAtEvent, stepAtFire, stepAtDecisiveHit null); damage by up to three scripted RuleDealDamage rules from the enemy (QualifyLifecycleScenario.RealHit); in combat at the decisive hit, inCombat false at the post-hit sample; ownership 4.5 s later; droppedDelta and completedDelta 0; the stage 'dropped: the course was stopped' and walk result 'Interrupt' about 7.4 m are the previous out-of-combat cell's (droppedDelta 1, records 185933Z/190242Z unconsciousOutOfCombat), not caused by the hit; -2 HP and 6 s non-recovery kept; next probe samples combat continuing or ending, ownership, height, landing, revival and the first legal action for the flyer and a grounded comparison.
- **R1-F9** — `fixed` — commits: `580bec0d10`
  README 'Owned flyers and pending releases': QualifyCostScenario's sequence (Outcome land at 2 m, Seconds(2), SetEnabled(false), Seconds(2), sample disabledOwned 0); the landing's completion time not recorded; pending releases retried by FlightApi.Tick -> Controller.Tick inside the 'controller' marker (FlightApi.cs FrameCost.Begin before Tick); the switch itself and the host cleanup outside the marker named as untimed. Observer inventory and measured figures unchanged.
- **R1-F13** — `fixed` — commits: `580bec0d10`
  PLAYTEST combat row 'at 5.5 m': for the player to see whether Acid Splash is cast; the lab has not shown it: s19-height-open checks only that the kobolds' melee (flail) does not reach a flyer at 5 m set by the harness, auto-use cleared, no casts; recorded in-range Acid Splash casts are at 0.5 m (s19-combat-open). Takeoff sequence and Fly recipient wording kept.
- **R4-F1** — `fixed` — commits: `580bec0d10`
  Coverage rows now add the independent verifier's own problems (run-summary verdict.problems beyond check failures): S18 Take 'stationary member' on both frozen runs (183857Z, 184237Z) with the harness Take check passing; the retained formation entry lists the verifier's Take rejection in every FINAL run (final-1 195229Z stationary member, 195612Z wrong change of course; final-r2 073148Z, 073533Z; final-r4b) apart from S22's harness Take; the history row corrected. s15-direct-open described as injected Ctrl samples and direct altitude commands; a new row cites Page Up delivered through the game window's key messages in s19-next-open (152139Z, 152628Z: 0.5 -> 1.5 m, 2 m charged, delivered and handled). Chandelier: at the one 0.9 s sample line empty, allowed and red false, no click; cause unconfirmed; the exporter now keeps failing checks' data, so these values are in records 181309Z/181403Z (and 094018Z/094110Z).
- **R4-F2** — `fixed` — commits: `580bec0d10`
  PLAYTEST retained-failures intro no longer claims compliance: FINAL batteries re-ran cells whose two attempts were used; those launches are diagnostic, never qualification attempts, cells open. New section 'Attempts beyond two' lists each frozen launch against its earlier FINAL attempts (from the ledger): chandelier (final-r2 climb, final-r2b refusal; r4b diagnostic, the 3 s probe not run), controller passage (final-1, final-r2; r4b diagnostic), and every other exhausted cell; counted second attempts (real-time lockout r4, stale cost cells, the intermittent arch setup) named; final-r4c's lockout result diagnostic; the same rule stated for final-k2 and final-r2. The indoor Call of the Wild pass is diagnostic, not qualification evidence. No setup relaunched.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on 580bec0d: 965 / 7 / 123. No native run in this round; the corrections use the existing final-r2..r4c records. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
