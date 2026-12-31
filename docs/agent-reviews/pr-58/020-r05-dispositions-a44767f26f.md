<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r05-dispositions-a44767f26f part=1/1 sha256=a44767f26ff2d4347a13291f58a151e239e2761988513fa6ca88abb34fc931d9 -->
### Claude — finding dispositions — round 5

Candidate after corrections: `ac0e53d9f4e97ea9f0847792fd10fac85c160b65`

- **R1-F13** — `fixed` — commits: `ac0e53d9f4`
  PLAYTEST rows 'a later turn' and 'at 5.5 m': s19-height-open records 153153Z/153617Z: weapon StandardFlail is the flyer's; cell 'high' attacks 0, moved 0, standardAfter true, issuedStandard null and commands none (the game's click prediction issued no attack; CombatNextScenario.cs comment at the height-high check), so nothing was refused; enemyTurnsFlyerHigh: Kobold (StandardSpear) and Kobold Hunter (MasterworkShortbow) both UnitAttack->Baron (grounded), refusalsOfThisEnemy 0; enemyTurnsPartyHigh: spear kobold no command, hunter attacks the airborne Baron (hit); opportunity low 'Kobold->Flight Tester (miss)', high none. The 5.5 m Acid Splash click is the player's observation, not shown by the lab; recorded in-range casts at 0.5 m (s19-combat-open).
- **R4-F2** — `fixed` — commits: `ac0e53d9f4`
  PLAYTEST 'Attempts beyond two': lockout 'taken' half blocked in S17 (s17-h8/h9; FREEZE-2 names s17-r2a 052706Z/063008Z; 1a7cf7a8 left it blocked): final-r2, final-r4 and final-r4c lockout results diagnostic (no longer counted), the same runs' price/retry/next-turn cells unaffected; Flight-alone s17-save-motion-write blocked in S17 (041049Z, 043534Z; 051302Z not credited): FINAL passes 082732Z, 172313Z diagnostic, Call of the Wild credited (052101Z; 082822Z, 172403Z); Call of the Wild walker spent comparison failed final-1 191434Z and final-r2 053122Z, pass 182501Z diagnostic. Also from the sprint pages: indoor arch, pad passage, climb controller (S18), walk-owner reversals (S18), pad moving Land (S17, kept blocked after e55ce486/1b24df0b), real-time disable cancellation (S17), Flight-alone arch setup (S20 s20-8, s20-9): every FINAL run diagnostic, including final-1/k2/r2. Fresh allowances cited with their setup changes: gather exit (S20 B3, 7ebc9c22), passage-turn sill (80a3eb79), pad moving refusal (e55ce486), S18 stop one (s18-r3a). Coverage double daggers moved to the cell (s16-orders-open lockout, s17-save-motion-write Flight alone, s19-combat-spell-open walker comparison, s09-pad-edges moving Land, s17-disable-open cancellation, s20-passage Flight alone); the intro states the two outcome changes (indoor arch pass, walker comparison pass), both diagnostic.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on ac0e53d9: 965 / 7 / 123. No native run; corrections use existing records and sprint pages. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
