# Sprint 13 · Stage B results: the recipient flies on the spell

Tested source `d1d2d40`: every scenario on this page ran on that one build, on both stacks. The product DLL `f6b7592b…`, harness `7b0dc227…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 648 behavior tests, 7 build-input checks, 87 runtime-lab checks (88 at the head, with the extended Stage B verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-B.json](STAGE-B.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (Flying on the spell).

This is round 5, which corrects Codex's open R1-F9, R4-F1 and R4-F2 (round 4 verified R2-F4, R3-F1 and R3-F2); runs of earlier builds are superseded. The branch head adds only Stage B's round-5 sanitized records as gate fixtures, the extended verdict self-test (set aside at the tested commit, whose fixtures predated round 5's fields) and these documents. The product, harness and verdicts are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. None of this is physical input. Spell flight is admitted because the harness requested it, except in the negative control. What each cell observed is one of:
- **drawn UI:** the game's own bar slot or the flight panel's button, its sprite, light and drawn text, pressed with injected UGUI pointer events (as in `s05-toolbar`);
- **command path:** the player's command entry points (the height keys' command, the aiming gesture fed by the injected aiming input, the Fly command's own click handler) called by the harness;
- **internal reading:** a value the product or the game reports (a speed, a price, a check result, a stored slot), read by the harness;
- **drawn readout:** the flight readout's lines as the game drew them, with the frame.

## The command and the source (`s13-fly-play-open`, 19/19 on each stack)

| | Flight alone (`20261218T151049Z`) | Call of the Wild (`…144717Z`) |
|---|---|---|
| The game's bar slot for the recipient (drawn UI) | A `FlyCommandSlot` titled "Fly" on the recipient's own drawn slot, with the spell's own sprite and its drawn active mark hidden on the ground; its drawn hover text "Click to take off to 0.5 m on the Fly spell. Free out of combat. Fly: 4:57 left." The caster's bar has no Fly command (the bar's own slot lookup: internal reading) | The same, with that mod's sprite (built at run time, unnamed; compared by reference) |
| UGUI press and release (drawn UI) | Takes off on the spell; the slot's drawn active mark shows. Another lands it; the mark is hidden. Every click is the recipient's own, on its own slot | The same |
| Holds (drawn UI) | Held while a key takes off (the order shown changed), while the selection changes, or while the effect is replaced by a recast: released, each does nothing | The same |
| The panel's Confirm held across a recast (drawn UI, the diagnostic panel shown as test setup) | A grounded takeoff plan; Confirm pressed; the Fly effect recast (a same-price replacement) and the panel redrawn with the plan kept; released: "the order's speed, source or turn changed while the button was held; nothing was done", still grounded. A fresh press takes off on the new effect | The same |
| Drag and unrelated shortcuts | A drag of the command is refused (the game's drag call); the recipient's other shortcuts are all still stored, the same, and usable (internal reading) | The same |
| One free slot, then a full bar (internal reading and command path) | The product places the command in the free slot; once a shortcut fills it, over the full bar's last place (139). The command's own click then takes off and lands, and every stored shortcut, including the one under it, is unchanged. **The drawn full bar was not observed**: the game draws only the bar's visible page | The same |
| The store of it | Keeps an empty slot; the command still shows | The same |
| No Wings: the player's ascend (command path) | Takes off on the spell, climbs, lit, lands with the spell going on | The same |
| Wings and Fly both on | The generic ascend takes the Wings; the Fly command refuses that flight; after landing it takes off on the Fly effect | The same, with `FlyBuff` |
| The Wings icon beside the spell | With the Wings off and Fly on, a UGUI click on the Wings icon (drawn UI) turns the Wings on and takes off on them, never the spell: the Wings icon's drawn active mark shows, the Fly command's does not. The Fly command's own click (command path) then takes off on the spell; a UGUI click on the Wings icon is refused ("Wings: refused: flying on the Fly spell; land with its own Fly command first") and nothing changes: the Wings' drawn mark hidden, the Fly command's shown. The icons' hover texts are the slots' hint text (internal reading); the Wings icon's drawn tooltip was not observed | The same |
| A second spell flyer, an airborne cast | Each on its own effect at 6.096 m/s; the airborne Sorcerer casts Fly on the Wizard (3 → 2 uses), staying at 0.5 m | The same |
| Landing | Both land on their commands and move at the speed each had just before its takeoff | The same |

**Call of the Wild's own Fly changes ground speed.** On that stack the main character's ground speed is 3.048 m/s (30 ft) before the cast and 4.064 m/s (40 ft) with that mod's Fly on, on the ground, in and out of turn-based combat. Flight changes speed only while airborne on the spell.

## The boundary (`s13-fly-unrequested-open`, 7/7, Call of the Wild, `20261218T150217Z`)

The harness makes no request:
- Flight's own Fly is off, Call of the Wild's is verified, and spell flight is not admitted.
- The Wizard learns, prepares and casts that mod's Fly; its effect is recognized.
- No command is drawn and no source is active.
- The player's ascend and the direct takeoff are refused ("no flight source: this character needs active wings or a Fly spell to fly").
- The Wings still take off and land as before.

## Speed, prices and approvals in turn-based combat (`s13-fly-budget-open` pilot off 21/21, `s13-fly-budget-pilot-open` pilot on 27/27, both stacks)

All on the flyer's turn in the game's own turn-based combat, through the command path, with prices and spending read from the game's own turn budget (internal reading). The main character's armor and shield are removed first (test setup). For 40 ft, medium armor or a medium load is put back. A speed restriction is the game's own Slowed condition (test setup), which halves the engine's speed and changes nothing else in the engine; both stacks' Fly make the flyer immune to difficult terrain.

| Measurement | Pilot off | Pilot on |
|---|---|---|
| Airborne speed, unburdened | 6.096 m/s (60 ft); ground 3.048 m/s on Flight alone, 4.064 m/s on Call of the Wild | The same |
| Medium load | 40 ft (the engine's 4.064 m/s); light again 60 ft | The same |
| 1 m up / 1 m down (height keys) | 2.0 m / 0.5 m charged | The same; the climb's check shown first ("Fly +8, 45% to succeed"), then rolled |
| A climb key's confirmation across a speed change (risk unchanged) | (pilot only) | The preview at 60 ft; Slowed; the next press previews again (nothing spent, climbed or rolled); the press after it rolls and climbs 1 m, charged 0.656 s (2 m at 3.048 m/s) |
| A 3 m move with a 1 m climb, exactly its displayed total available | Shown 5.0 m (H + 2V), charged 5.0 m, arrives at its point and height, at 60 and 40 ft | Shown 4.0 m (max(H,V) + V), charged 4.0 m, arrives |
| 10 cm short | Refused before the click, nothing spent | The same |
| A fresh 3 s move, 10 m level | Travels 10 m, leaves the rest | The same |
| The whole move (18.287 m at 60 ft, 12.191 m at 40 ft: the budget less 1 mm for rounding) | Travelled exactly; 0 to 0.05 m left (Call of the Wild's 60 ft: charged 18.238 m by the game's walk); the engine's movement time 2.99–3.02 s; the last readings on the acting turn | The same: 0 m left; 3.00–3.02 s |
| A stopped order (10 m, stopped by the game's own stop) | Stopped after 6.12–6.14 m and settled at 6.28–6.38 m flown (the game's stop carries on 0.16–0.24 m); charged exactly what it flew; no further leg, nothing more charged | Stopped after 6.33–6.42 m, settled at 6.55–6.60 m; the same |
| A right-angle corner from the order's heading | (pilot only) | Shown 4.524 m ("move 9.8 ft + 90° sharp 5 ft"), charged 4.518 m on Flight alone and 4.561 m on Call of the Wild (the game's walk); its check rolled with the forced die and drawn in the readout: "Fly d20 20 +8 = 28 vs DC 15: success" |
| An approval at 60 ft clicked on the frame Slowed halves the speed (still affordable) | Not carried out: nothing spent, nobody moved, nothing rolled ("the order's speed, source or turn changed since it was shown"). A fresh order with Slowed still on is carried out: 3 m, charged 0.987 s on Flight alone and 0.984 s on Call of the Wild (3 m at 3.048 m/s is 0.984 s) | The same: 0.993 s and 0.992 s; the next turn begun Slowed is judged at 9.144 m (one move at 30 ft) |
| Landing by the command from 3 m (40 ft) | 1.5 m (half the drop); the same effect goes on | The same |
| Take off again (40 ft) | 0.5 m charged at the spell's 4.064 m/s; read again after it: the cast's own effect (its blueprint, caster, caster level and instance, live, time not reset), the caster's uses unchanged (0) | The same |
| Both sources in one turn (a fresh turn begun airborne on the spell, its threshold the spell's 18.288 m) | (pilot only) | The Fly command lands; the Wings are granted and switched on (test setup); the Wings take off to 1.5 m, charged 1.5 m with no check; 7 m flown on them is judged at the turn's own threshold (9.144 m on Flight alone, 12.192 m on Call of the Wild), not the spell's: forecast routine flight, the turn ends with no check |

**From a turn begun on the ground** (the stack's ground speed below the spell's 6.096 m/s), on each stack and in each mode:
- The spell's 0.5 m takeoff is charged 0.08202 s, which is 0.5/6.096, explicit and generic alike, and never rolls.
- Exactly affordable, it is made. 10 cm short, it is refused with nothing spent.
- Overloaded, it is refused ("Fly carries at most a heavy load") with nothing spent.
- A takeoff to 1.5 m is charged 0.4101 s: 2.5 m at the spell's speed (0.5 m plus 1 m of climb at twice its rise). With the pilot off it rolls nothing. With the pilot on, the metre above 0.5 m is a vertical climb: "Fly d20 20 +8 = 28 vs DC 20: success" (forced die). With a forced 1 it fails ("Fly d20 1 +8 = 9 vs DC 20: failure"), nothing is spent and the flyer stays on the ground; the retry in the same turn is refused without a roll ("a failed steep climb cannot be tried again this turn"). The 0.5 m takeoff after it rolls nothing.
- Slowed, the 0.5 m takeoff is charged 0.164 s (0.5 m at 3.048 m/s).
- A Fly press held across the end of the turn does nothing when released on the next.
- Pilot on: the turn's threshold is the spell's 18.288 m. A 6 m flight forecasts slow flight and the turn ends with that check, drawn in the readout: "slow flight at the end of the turn (flew 19.7 ft of 60 ft): Fly d20 20 +8 = 28 vs DC 10: success; still aloft".

The pilot's Fly check under the Wizard's CL 5 is **+8**: Dex +2, Good +4, half CL +2, no armor or load penalty, Medium size. CL 6's +9 is offline only. Every roll in these scenarios is a forced die (the harness's `ForcedDice`, 20 unless a 1 is queued).

**Level orders and the engine's walk.** An order that changes height is settled at its displayed total (within 15 cm). A level order is charged by the game's own walk. On this build a 10 m level order was charged 9.969–10.126 m and the 4.524 m corner 4.518–4.561 m; earlier builds' walks overran by up to 0.17 m (10.153 m in `20261218T080636Z`, the corner 4.69 m in round 3's runs). The harness allows 20 cm for level orders.

| Stack | Pilot off | Pilot on |
|---|---|---|
| Flight alone | `20261218T150742Z` | `…150347Z` |
| Call of the Wild | `…144356Z` | `…143937Z` |

## A Wings flight keeps its own threshold (`s07-travel-open`, 16/16 on each stack, and the pilot budget)

The Wings pilot's travel scenario adds one cell. On the flyer's next turn, after a 3 m order (normal move 9.144 m, forecast "Slow flight"), the character's speed is raised from 30 to 40 ft (test setup), it lands and takes off again on the Wings. The turn's threshold (9.144 m), its forecast and the 3 m flown are unchanged; only a takeoff on the spell sets its own. In the pilot budget's mixed-source turn the Wings return to the turn's own threshold after a spell flight (9.144 m on Flight alone; 12.192 m on Call of the Wild, whose Fly raises the character's own speed to 40 ft), not the spell's 18.288 m. Runs `20261218T151245Z` and `…144939Z`.

## The cast (`s13-spell-cast`, 13/13 on each stack)

Stage A's cast and dispel, with one change: the effect is the recipient's flight source (`KingmakerFlightFlyBuff`, or that mod's `FlyBuff`) and the target stays on the ground until it takes off. Runs `20261218T151439Z` and `…145144Z`.

## The gate's verdicts

The verdicts read each scenario's own record (complete at the end) for the stack the run staged, measurement by measurement. In round 3 they also require:
- the recipient as the actor of every UI click;
- the engine's load speed, the exact order's available budget and its arrival, the short order's budget;
- fresh readings after the second takeoff (the same effect, its time not reset, the caster's uses);
- the corner's and the sustain's rolls in the drawn readout;
- the stale approval at the restricted speed and the fresh order charged at it, the restricted turn's threshold, the restricted takeoff;
- the minimum takeoff without a roll, the higher one's DC 20 check, its failure and refused retry;
- the climb key's confirmation across the speed change;
- the whole budget requested and travelled;
- the panel Confirm held across the recast;
- (round 4) the recipient's own drawn slot and its drawn active mark, the Wings toolbar's drawn marks, the cast's own effect through the landing and the second takeoff, and the mixed-source turn;
- (round 5) the cast and every effect of the cycle live (active, not suppressed, time left, a caster and an instance), the takeoff, landing and second takeoff clicked for the recipient, and the mixed-source turn fresh and begun at the spell's threshold.

The positive fixtures are these records, sanitized (`tests/runtime/fixtures/s13b`). Each named negative keeps every label passing and is rejected through `Get-RunVerdict`; round 3 adds a changed UI actor, a removed or contradicted load speed, changed exact and short budgets, a false arrival, removed drawn rolls, a replaced effect or changed caster reading after the second takeoff, and a shortened order presented as the full move, among others.

## Regressions

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T151530Z`, 20/20 | `…145302Z`, 20/20 |
| `s03-hover-unload` | `20261218T151619Z`, 6/6 | `…145418Z`, 6/6 |
| `s07-budget-open` | `20261218T151703Z`, 11/11 | `…145524Z`, 11/11 |
| `s08-aim-steady-open` | `20261218T152008Z`, 12/12 | `…145855Z`, 12/12 |

`s03-source-play` fails at its climb on this lab's fast-start fixture ("higher airspace is unverified") identically on Stage A's build (`20261218T080025Z`), which changes nothing about flight. It is a limit of that fixture's spot, not a Stage B change.

## The Wings several-pieces residual (`s07-budget-open`, 40 ft, a metre to spare)

The Wings order of this case is quoted 9.593 m: a 7.069 m route of two pieces, a 1 m climb (1 m of movement) and a 71° bend (1.524 m). The settlement charges the walk as it goes and the climb's 1 m "extra" against the walk's overrun, keeping 0.1 m of that extra back for the walk's final overrun after its last progress tick (`ProgressCharge.HoldbackMetres`, Sprint 8, unchanged since: every commit touching it is in `main`). When the engine's walk of the route runs long enough that its final overrun exceeds that allowance, the excess is charged as a residual.

| Run | Build | Walk (m) | Extra charged (m) | Residual (m) | Charged / quoted (m) |
|---|---|---|---|---|---|
| `20261218T113759Z` | `41a47f8` | 7.2629 | 0.8148 | 0.0091 | 9.6018 / 9.5927 |
| `…132647Z` | `726c038` | 7.2647 | 0.8148 | 0.0108 | 9.6035 / 9.5927 |
| The other 16 runs since `472aae5` (2026-12-14 to today) | various | 7.063–7.2415 | 1 − (walk − route) | 0 | 9.5927 / 9.5927 |

So it appears whenever the walk of that route exceeds about 7.254 m; the longest passing walk is 7.2415 m. It is not new to Sprint 13 in its cause (the settlement and its allowance are unchanged), but before Sprint 13 no run walked that far. **Correction:** round 4 cited `20261214T233727Z` as an earlier instance; that run was on `4bac986`, before `472aae5` changed this allowance, so it says nothing about the current settlement. That attribution is withdrawn. On this round's build both stacks passed (`…151703Z` walk 7.063 m, `…145524Z` 7.108 m). The residual stays an open Sprint 8 settlement limit for the owner: it overcharges a long multi-piece Wings order with a climb by about a centimetre, and never undercharges.

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T030209Z`, `…030713Z` budget | The altitude call priced height metre for metre; the load case ran after the armor; the landing was measured at the wrong speed | Product: the altitude call at the source's rates. Harness: the player's commands, load first |
| `…035809Z` play | The recruit's bar was never built | Harness: build it as the UI does |
| `…061546Z` play (Call of the Wild) | The landing was compared with the speed before the cast | Harness: the speed just before the takeoff |
| `…062937Z` cast | Stalled in the launcher's owner inventory before staging; stopped | The lab's recovery released it (copy verified unstaged) |
| `…075038Z`, `…075330Z` budget | An overload set three frames before the click had been recomputed by the game; a hold across a turn reached a rebuilt slot; the threshold exists only under the pilot | Harness: overload set and clicked in one frame; the hold judged by what happened; the threshold cell under the pilot |
| `…075645Z` unrequested | Every measurement right; the check read a null string wrongly | Harness |
| `…080636Z` budget | The 10 m level order charged 10.153 m, 3 mm past the 15 cm then allowed | Harness: level orders within 20 cm, the engine's walk |
| `…083422Z` play, `…084001Z` pilot (Call of the Wild) | That mod's sprite is unnamed; its corner overran 15 cm by 1 mm | Harness: the sprite compared by reference; the corner as a level order |
| `…103245Z` pilot, `…103637Z` budget (round 3's first build) | The approval was carried out: the restriction had been set before the click, the aiming preview re-quoted at the new speed and showed it, so the click was a fresh approval (round 2's version passed only because the game reverted the load mid-gesture). The cycle's landing ran off the flyer's turn | Harness: the restriction on the click's own frame; the cycle on the flyer's turn |
| `…104000Z` play | Every check passed; the verdict expected an instance suffix on the active source's name | Verdict |
| `…104205Z` travel | The Wings make the flyer immune to difficult terrain: the speed never changed | Harness: the speed itself raised for the Wings cell |
| `…104905Z` pilot | Every check passed; the corner's roll was drawn as one line of a two-line readout entry, which the verdict compared whole | Verdict: compared by line, applied unchanged to every run here |
| `…110957Z` pilot (Call of the Wild) | That mod's Fly also makes the flyer immune to difficult terrain: no restriction held | Harness: the Slowed condition, on both stacks |
| `…123852Z` pilot (Call of the Wild, round 4's first build) | The mixed-source cell passed but left the flyer landed on the Wings; the cases after it need the flyer on the spell | Harness: the Fly command takes off again at the cell's end |
| `…132647Z` Wings prices (`s07-budget-open`, Flight alone, `726c038`) | 10/11: the same case, walk 7.265 m, residual 10.8 mm (see "The Wings several-pieces residual"; the earlier attribution is withdrawn) | The next build's run passed |
| `…113759Z` Wings prices (`s07-budget-open`, Call of the Wild, `41a47f8`) | 10/11: the 40 ft several-pieces case with a metre to spare; see "The Wings several-pieces residual" | Rerun once with that reason: `…120830Z`, 11/11 |
| `…120054Z`, `…132626Z`, `…151420Z` | Game start-up abort (`steam_api64`), no result | Retried once: `…120115Z`, `…132647Z`, `…151439Z` |

Not covered in this stage: the end of the spell in flight (Stage C), saves of a spell flyer (Stage D). Physical input, controller delivery, the drawn full bar, and the destination previews and gamepad with Fly were not observed. Spell flight is admitted only in authorized lab runs until Stages C and D complete.
