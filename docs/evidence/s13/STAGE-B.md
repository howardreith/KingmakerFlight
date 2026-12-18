# Sprint 13 · Stage B results: the recipient flies on the spell

Tested source `6367421`. The product DLL `32ccb522…`, harness `e5ce8a1c…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 639 behavior tests, 7 build-input checks, 87 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-B.json](STAGE-B.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (Flying on the spell).

The branch head adds only Stage B's two cast records as gate fixtures and these documents; the product and harness are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. The Fly command is clicked through its bar slot, and height and orders go through the player's command path and the injected aiming input. None of this is physical input.

## The command and the source (`s13-fly-play-open`, 11/11 on each stack)

| | Flight alone | Call of the Wild |
|---|---|---|
| Recipient's bar | "Click to take off to 0.5 m on the Fly spell. Free out of combat. Fly: 4:58 left." The caster's bar shows nothing | The same, with that mod's Fly |
| A store of the command | The slot keeps an empty entry (`MechanicActionBarSlotEmpty`); the command still shows | The same |
| No Wings: the player's ascend | Takes off on the spell, climbs, the command is lit, it lands and the spell goes on | The same |
| Wings and Fly both on | The generic ascend takes the Wings; the Fly command refuses that flight ("flying on another source; land with that source's own command first"); after landing the command takes off on the Fly effect | The same, with `FlyBuff` |
| A second spell flyer | Both take off on their own commands at the same time, each on its own effect, both at 6.096 m/s (60 ft) | The same |
| An airborne cast | The airborne Sorcerer casts Fly on the Wizard (one use spent: 3 → 2) and stays at 0.5 m on its own spell | The same |
| Landing | Both land on their commands and move at the speed each had just before its takeoff (3.048 m/s) | The same (4.064 m/s, see below) |

**Call of the Wild's own Fly changes ground speed.** On that stack the main character's ground speed is 3.048 m/s (30 ft) before the cast and 4.064 m/s (40 ft) with that mod's Fly on, still on the ground. Flight changes speed only while airborne on the spell, so this comes from that mod's buff. A first run on this stack (`20261218T061546Z`) compared the landing with the speed before the cast and failed. The check now compares with the speed just before the takeoff.

## Speed and prices in turn-based combat (`s13-fly-budget-open` pilot off, `s13-fly-budget-pilot-open` pilot on; 14/14 each, both stacks)

All on the flyer's turn in the game's own turn-based combat. The main character's armor and shield are removed first (test setup). For 40 ft, medium armor or a medium load is put back.

| Measurement | Pilot off | Pilot on |
|---|---|---|
| Airborne speed, no armor, light load | 6.096 m/s (60 ft); ground 3.048 m/s | The same |
| Medium load | 40 ft (4.064 m/s); light again 60 ft | The same |
| 1 m up from 3 m (height keys) | 2.0 m charged | Refused before anything is spent: "climbing 1.0 m straight up costs 6.6 ft of movement (twice the rise) and needs a Fly check, DC 20 (vertical climb): Fly +8, 45% to succeed…" (the check shown first, as for any steep climb) |
| 1 m down | 0.5 m charged | 0.5 m charged |
| A 3 m move with a 1 m climb, approved with exactly its displayed total | Shown 5.0 m (H + 2V), charged 5.0 m, at 60 and at 40 ft | Shown 4.0 m (max(H,V) + V), charged 4.0 m, at 60 and at 40 ft |
| 10 cm short of that total | Refused before the click, nothing spent: "not enough movement left: 16.4 ft needed, 16.1 ft left" | Refused: "13.1 ft needed, 12.8 ft left" |
| A fresh 3 s move (18.288 m at 60 ft, 12.192 m at 40 ft), level 10 m | Travels 10 m; leaves 8.1–8.3 m at 60 ft and 2.1–2.2 m at 40 ft | The same |
| Landing by the command from 3 m (40 ft) | 1.5 m charged (half the drop); the same effect instance goes on | The same (max(H, V/2) = 1.5 m) |
| Take off again by the command | 0.5 m charged; no slot spent, no new effect | The same |

The Fly check modifier the pilot shows for the main character under the Wizard's CL 5 is **+8**, as B4 requires: Dex +2, Good +4, half CL +2, no armor or load penalty, Medium size. CL 6's +9 is covered only by the offline tests.

| Stack | Pilot off run | Pilot on run |
|---|---|---|
| Flight alone | `20261218T070527Z` | `20261218T063539Z` |
| Call of the Wild | `20261218T065005Z` | `20261218T065233Z` |

## The cast (`s13-spell-cast`, 13/13 on each stack)

Stage A's cast and dispel, with one change: the effect is now the recipient's flight source (`KingmakerFlightFlyBuff`, or that mod's `FlyBuff`), and the target is still on the ground until it takes off. Runs `20261218T063232Z` (Flight alone) and `…064658Z` (Call of the Wild). These two records replace Stage A's cast fixtures in the gate.

## Regressions on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T063745Z`, 20/20 | `…065500Z`, 20/20 |
| `s03-hover-unload` | `…063837Z`, 6/6 | `…065613Z`, 6/6 |
| `s07-budget-open` (Wings prices) | `…063942Z`, 11/11 | `…065718Z`, 11/11 |
| `s08-aim-steady-open` (Wings aiming) | `…064315Z`, 12/12 | `…070110Z`, 12/12 |

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T030209Z`, `…030713Z` budget | The altitude call priced height metre for metre; the load case ran after armor, which cannot come off in combat; the landing was measured at the wrong speed | Product: the altitude call prices height at the source's rates. Harness: the player's commands, load first, set the load directly (test setup) |
| `…035809Z` play | The recruited Sorcerer's bar had never been built, so its command could not show | Harness: build the bar as the UI does when the character is first shown |
| `…061546Z` play (Call of the Wild) | The landing was compared with the speed before the cast; that mod's Fly raises ground speed | Harness: compare with the speed just before the takeoff; both speeds recorded |
| `…055950Z`, `…063458Z`, `…063518Z`, `…063924Z` | Game start-up abort (`steam_api64`), no scenario result | Retried once each (the second budget abort had its own retry) |
| `…062937Z` cast | Stalled about 15 minutes in the launcher's owner-state inventory, before any baseline or staging; stopped | The lab's recovery released it: interrupted before staging, copy verified unstaged, nothing to restore |

Not covered in this stage: the end of the spell in flight (Stage C), saves of a spell flyer (Stage D). Physical input, controller delivery and the destination previews and gamepad with Fly were not observed here.
