# Sprint 13 · Stage B results: the recipient flies on the spell

Tested source `e1cc1f5`. The product DLL `a7bfffed…`, harness `c7563472…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 644 behavior tests, 7 build-input checks, 87 runtime-lab checks (88 at the head, with the Stage B verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-B.json](STAGE-B.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (Flying on the spell).

This is round 2, which corrects Codex's R1-F1..F11; round 1's runs are superseded. The branch head adds only Stage B's sanitized native records as gate fixtures, the verdict self-test and these documents; the product and harness are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. The Fly command and the Wings icon are pressed through the game's UI with the UGUI events of `s05-toolbar`, and height and orders go through the player's command path and the injected aiming input. None of this is physical input. Spell flight is admitted because the harness requested it, except in the negative control.

## The command and the source (`s13-fly-play-open`, 18/18 on each stack)

| | Flight alone (`20261218T090101Z`) | Call of the Wild (`…091919Z`) |
|---|---|---|
| The game's bar slot for the recipient | A `FlyCommandSlot` titled "Fly", drawn with the spell's own sprite, unlit on the ground; its drawn hover text "Click to take off to 0.5 m on the Fly spell. Free out of combat. Fly: 4:57 left." The caster's bar shows nothing | The same, with that mod's sprite (built at run time, unnamed; compared by reference) |
| UGUI press and release | Takes off on the spell; the slot lights. Another lands it; unlit | The same |
| Holds | Held while a key takes off (the order shown changed), while the selection changes, or while the effect is replaced by a recast: released, each does nothing ("what the Fly button would do changed while it was held; nothing was done") | The same |
| Drag and unrelated shortcuts | A drag of the command is refused; the recipient's other shortcuts are all still stored, the same, and usable | The same |
| One free slot, then a full bar | The command shows in the free slot; once a shortcut fills it, it is drawn over the full bar's last place (139), still takes off and lands, and every stored shortcut, including the one under it, is unchanged | The same |
| The store of it | Keeps an empty slot; the command still shows | The same |
| No Wings: the player's ascend | Takes off on the spell, climbs, lit, lands with the spell going on | The same |
| Wings and Fly both on | The generic ascend takes the Wings; the Fly command refuses that flight; after landing it takes off on the Fly effect | The same, with `FlyBuff` |
| The Wings icon beside the spell | With the Wings off and Fly on, the Wings action turns the Wings on and takes off on them, never the spell; its icon lit, the Fly command not. On the spell with the Wings also on, the Wings action refuses ("Wings: refused: flying on the Fly spell; land with its own Fly command first"), nothing changes, its icon unlit and the Fly command lit | The same |
| A second spell flyer, an airborne cast | Each on its own effect at 6.096 m/s; the airborne Sorcerer casts Fly on the Wizard (3 → 2 uses), staying at 0.5 m | The same |
| Landing | Both land on their commands and move at the speed each had just before its takeoff | The same |

**Call of the Wild's own Fly changes ground speed.** On that stack the main character's ground speed is 3.048 m/s (30 ft) before the cast and 4.064 m/s (40 ft) with that mod's Fly on, still on the ground. Flight changes speed only while airborne on the spell.

## The boundary (`s13-fly-unrequested-open`, 7/7, Call of the Wild, `20261218T093859Z`)

The harness makes no request:
- Flight's own Fly is off, Call of the Wild's is verified, and spell flight is not admitted.
- The Wizard learns, prepares and casts that mod's Fly; its effect is recognized.
- No command is drawn and no source is active.
- The player's ascend and the direct takeoff are refused ("no flight source: this character needs active wings or a Fly spell to fly").
- The Wings still take off and land as before.

## Speed, prices and approvals in turn-based combat (`s13-fly-budget-open` pilot off 19/19, `s13-fly-budget-pilot-open` pilot on 22/22, both stacks)

All on the flyer's turn in the game's own turn-based combat. The main character's armor and shield are removed first (test setup). For 40 ft, medium armor or a medium load is put back.

| Measurement | Pilot off | Pilot on |
|---|---|---|
| Airborne speed, unburdened | 6.096 m/s (60 ft); ground 3.048 m/s | The same |
| Medium load | 40 ft; light again 60 ft | The same |
| 1 m up / 1 m down (height keys) | 2.0 m / 0.5 m charged | The same; the climb's check shown first ("Fly +8, 45% to succeed"), then rolled |
| A 3 m move with a 1 m climb, exactly its displayed total | Shown 5.0 m (H + 2V), charged 5.0 m, at 60 and 40 ft | Shown 4.0 m (max(H,V) + V), charged 4.0 m |
| 10 cm short | Refused before the click, nothing spent | The same |
| A fresh 3 s move, 10 m level | Travels 10 m, leaves the rest | The same |
| The whole move less 0.4 m (17.888 m at 60 ft, 11.792 m at 40 ft) | Travelled exactly; 0.22–0.45 m left; movement time from the engine | The same |
| A stopped order (10 m, stopped by the game's own stop) | Flew about 6 m; charged what it flew (within 15 cm); no further leg, nothing more charged | The same |
| A right-angle corner from the order's heading | (pilot only) | Shown 4.524 m ("move 9.8 ft + 90° sharp 5 ft"), charged 4.689–4.693 m (the game's walk), its check rolled and drawn: "Fly d20 20 +8 = 28 vs DC 15: success" |
| An approval at 60 ft clicked once the speed is 40 ft (still affordable) | Not carried out: nothing spent, nobody moved, nothing rolled ("the order's speed, source or turn changed since it was shown"); a fresh click is | The same |
| Landing by the command from 3 m (40 ft) | 1.5 m (half the drop); the same effect goes on | The same |
| Take off again (40 ft, ground speed lower) | 0.5 m charged at the spell's 4.064 m/s; no slot spent, no new effect | The same |

**From a turn begun on the ground** (ground speed 3.048 m/s, the spell's 6.096 m/s), on each stack and in each mode:
- The spell's 0.5 m takeoff is charged 0.08202 s, which is 0.5/6.096, explicit and generic alike.
- Exactly affordable, it is made. 10 cm short, it is refused with nothing spent.
- Overloaded, it is refused ("Fly carries at most a heavy load") with nothing spent.
- A takeoff to 1.5 m is charged 0.4101 s: 2.5 m at the spell's speed (0.5 m plus 1 m of climb at twice its rise).
- A Fly press held across the end of the turn does nothing when released on the next.
- Pilot on: the turn's threshold is the spell's 18.288 m. A 6 m flight forecasts slow flight and the turn ends with that check: "slow flight at the end of the turn (flew 19.7 ft of 60 ft): Fly d20 20 +8 = 28 vs DC 10: success; still aloft".

The pilot's Fly check under the Wizard's CL 5 is **+8**: Dex +2, Good +4, half CL +2, no armor or load penalty, Medium size. CL 6's +9 is offline only.

**Level orders and the engine's walk.** An order that changes height is settled at its displayed total (within 15 cm). A level order is charged by the game's own walk, which overran by up to 0.169 m here: a 10 m order charged 10.153 m (run `20261218T080636Z`, kept below), and the corner 0.165–0.169 m. The harness allows 20 cm for level orders.

| Stack | Pilot off | Pilot on |
|---|---|---|
| Flight alone | `20261218T090258Z` | `…090558Z` |
| Call of the Wild | `…092137Z` | `…092456Z` |

## The cast (`s13-spell-cast`, 13/13 on each stack)

Stage A's cast and dispel, with one change: the effect is the recipient's flight source (`KingmakerFlightFlyBuff`, or that mod's `FlyBuff`) and the target stays on the ground until it takes off. Runs `20261218T090006Z` and `…091803Z`, the gate's cast fixtures.

## The gate's verdicts

The verdicts read each scenario's own record (complete at the end) for the stack the run staged, measurement by measurement:
- the drawn slot, its sprite, light and hover text, the UI presses, the holds, the drag, the shortcuts and the bar placements;
- the Wings toolbar;
- the stack's Fly buff on each flyer, the speeds, the prices, at 60 and 40 ft, pilot on and off (told apart by their prices and rolls);
- the stale approval, the full moves, the stop, the corner, the ground-start takeoffs, the threshold and the hold;
- the same effect instance across the landing and the second takeoff;
- the boundary.

The positive fixtures are these records, sanitized (`tests/runtime/fixtures/s13b`). Each named negative keeps every label passing and is rejected through `Get-RunVerdict`:
- a removed or empty measurement;
- a mismatched actor or effect;
- exchanged pilot-mode payloads;
- the wrong stack's spell;
- stale cycle state;
- contradictory numbers.

## Regressions on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T090914Z`, 20/20 | `…092832Z`, 20/20 |
| `s03-hover-unload` | `…091006Z`, 6/6 | `…092944Z`, 6/6 |
| `s07-budget-open` (Wings prices) | `…091053Z`, 11/11 | `…093049Z`, 11/11 |
| `s08-aim-steady-open` (Wings aiming) | `…091417Z`, 12/12 | `…093433Z`, 12/12 |

`s03-source-play` fails at its climb on this lab's fast-start fixture ("higher airspace is unverified") identically on Stage A's build (`20261218T080025Z`), which changes nothing about flight. It is a limit of that fixture's spot, not a Stage B change.

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T030209Z`, `…030713Z` budget | The altitude call priced height metre for metre; the load case ran after the armor; the landing was measured at the wrong speed | Product: the altitude call at the source's rates. Harness: the player's commands, load first |
| `…035809Z` play | The recruit's bar was never built | Harness: build it as the UI does |
| `…061546Z` play (Call of the Wild) | The landing was compared with the speed before the cast | Harness: the speed just before the takeoff |
| `…062937Z` cast | Stalled in the launcher's owner inventory before staging; stopped | The lab's recovery released it (copy verified unstaged) |
| `…075038Z`, `…075330Z` budget | Round 2's first pass: an overload set three frames before the click had been recomputed by the game; a hold across a turn reached a rebuilt slot; the threshold exists only under the pilot | Harness: overload set and clicked in one frame; the hold judged by what happened; the threshold cell under the pilot |
| `…075645Z` unrequested | Every measurement right; the check read a null string wrongly | Harness |
| `…080636Z` budget | The 10 m level order charged 10.153 m, 3 mm past the 15 cm then allowed | Harness: level orders within 20 cm, the engine's walk |
| `…083422Z` play, `…084001Z` pilot (Call of the Wild) | That mod's sprite is unnamed; its corner overran 15 cm by 1 mm | Harness: the sprite compared by reference; the corner as a level order |
| `…055950Z`, `…063458Z`, `…063518Z`, `…063924Z`, `…093836Z` | Game start-up abort (`steam_api64`), no result | Retried once each |

Not covered in this stage: the end of the spell in flight (Stage C), saves of a spell flyer (Stage D). Physical input, controller delivery and the destination previews and gamepad with Fly were not observed. Spell flight is admitted only in authorized lab runs until Stages C and D complete.
