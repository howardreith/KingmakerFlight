# S17-6 · Sprint 16 player statements mapped to native cells

Sources: `docs/CONTROLS.md`, `docs/MANEUVERABILITY.md`, `docs/FLY-SPELL.md` on `claude/flight-s17-qualify`. There is no
repository `README.md`, so no row comes from it. Check prefixes are copied from `tools/RuntimeHarness/*.cs` and the
`RequiredChecks` tables in `scripts/runtime/FlightLab.Common.ps1`. Frozen results come from the Sprint 16 evidence page (as corrected: the exploration sill fails on both stacks),
Continuation 2: its results table, acceptance cases and status by owner item for `b71c642`. The owner checks are the
ones that page names.

Abbreviations. **FA** means Flight alone and **CotW** means with Call of the Wild 1.14.4c-2.1. **W** is the Wings
scenario and **S** its `-spell` variant. "n/m" counts the runs that passed out of all runs of that check in the frozen
matrix. "Not shown", "unstable" and "not applicable" are the evidence page's own words. "Not run" means the cell did not
exist at `b71c642`. Section names are shortened: **C·S16** is CONTROLS "Sprint 16 playtest changes", **C·Stuck** is
CONTROLS "When something looks stuck", **C·Support** is CONTROLS "Support boundary of this build", **C·Indoors** is
CONTROLS "Choosing a height indoors", **C·Direct** is CONTROLS "Direct flight in Sprint 15", **M·S16** is
MANEUVERABILITY "Sprint 16 adaptations", **M·Sources** is the MANEUVERABILITY "Source profiles" table and **F·Intro** is
the FLY-SPELL opening paragraph.

**Second freeze `f5477ae` (three passes).** Per-item status on [FREEZE-2.md](FREEZE-2.md). There, the turn-based passage
cells with the pilot off pass in all six runs, the turn-based sill included; every check of the reversal cells
(`direct reversal:`) passes in all 24 runs, with the lab's Sprint 15 verdict failing on the two rules that page names.

**Frozen results at `4ec97f8` (three passes).** The "Frozen result" column below is still `b71c642`. The three passes on
the Sprint 17 candidate are on the [evidence page](README.md). These rows read differently there:
- the exploration sill (`indoor sill:`) passes in every run of every pass, both stacks and both sources;
- the pictured land-and-walk (`passage pictured:`) passes in all 12 runs;
- real-time Stop (`realtime stop:`) and the real-time takeoff pass in all 23 runs;
- the turn-based passage cells (`passage door:`, `passage stop:`, `passage redirect:`, `passage unaffordable:`,
  `passage stop landing:`, `passage sill:`) ran only where the tavern's turn-based start did not hold: 5 of 12 runs;
- the reversal (`direct reversal:`) fails in every pass, for the causes the evidence page lists;
- the pinned teleport height (`teleport pinned:`) is unstable;
- Shift is an owner check;
- an approach that ends unused now says so (`attack repeat told:`, all six runs).

| Document § | Statement (short paraphrase, ≤ 20 words) | Cell(s) (scenario · check prefix) | Frozen result (b71c642) | Owner check |
|---|---|---|---|---|
| C·S16 One click | A priced turn-based level destination flies on one click (destinations and pilot on). | s16-orders-open, s16-orders-spell-open · `orders wobble:` | pass 4/4 (FA, CotW; W, S) | physical input (real mouse) |
| C·S16 One click | Still flies on that click if the pointer wobbles a few pixels or the camera settles. | s16-orders-open, -spell · `orders wobble:` (2 px wobble, 4 cm floor offset; camera settle not varied separately) | pass 4/4; S16-02 notes two floor materials not varied | physical input, cursor feel |
| C·S16 One click | After an arrival a still pointer previews again; the next click is priced first. | s16-orders-open, -spell · `orders again:` | pass 4/4 | — |
| C·S16 One click | A real change of price, risk or route still asks for one more click. | no s16 cell; nearest is s15-turn-wings-open · `direct reversal:` (price rise on reversal) | fail 2/2 (S16-03) | — |
| C·S16 One click | Destination controls on, pilot off: a level click flies on one click. | s16-configs-open · `configs pilot off:` | FA fail (not shown: flew on Wings, not the spell); CotW pass | — |
| C·S16 One click | Original controls with the pilot on: a turn-based click is Flight's priced order on one click. | s16-configs-open · `configs original:` | pass FA; CotW pass, though its `configs setup:` failed (setup not shown) | — |
| C·S16 One click | With both options off, a turn-based click is the game's own move. | s16-configs-open defaults click (recorded, not counted) | no counted cell | defaults click is an owner check (the game's move follows its path display for the real mouse) |
| C·S16 Failed maneuvers | A failed sharp turn or steep climb spends nothing. | s16-orders-open, -spell · `orders failed:` (154° turn; a steep climb is not varied) | pass 4/4 | — |
| C·S16 Failed maneuvers | The refusal names what still flies: within 45°, height in place, landing. | s16-orders-open, -spell · `orders refused:` | pass 4/4 | HUD wait-out and legibility by eye (S16-06) |
| C·S16 Failed maneuvers | After a failure, an order within 45° of the heading still flies. | s16-orders-open, -spell · `orders onward:` | pass 4/4 | — |
| C·S16 Failed maneuvers | The restriction ends next turn. | s16-orders-open, -spell · `orders next turn:` | pass 4/4 | — |
| C·S16 Combat log | Every pilot roll appears exactly once in the scrollable combat log. | s16-orders-open, -spell · `orders log:`, `orders bend:`, `orders failed:`; s16-realtime-open, -spell · `realtime rounds:` | orders: pass 4/4; rounds: pass 8/8 | combat log font and legibility (item 8) |
| C·S16 Combat log | Entry wording: actor · maneuver · modifier + die = total vs DC · result · consequence. | lines recorded by `orders failed:` and `orders refused:`; the wording itself is not a check condition | no cell for the wording | legibility by eye (S16-06) |
| C·S16 Combat log | Hovering an entry lists the Fly modifier's parts. | s16-orders-spell-open · `orders spell:` (spell parts only; Wings parts have no cell) | pass 2/2 (S on FA and CotW) | font (item 8) |
| C·S16 Combat log | The Fly check is untrained; Flight adds no Mobility ranks. | no cell | — | — |
| C·S16 Marker | An accepted order shows the game's four-part green indicator at the aerial endpoint while travelling. | s16-orders-open, -spell · `orders marker:`, `orders marker compare:` | pass 4/4 | look by eye (S16-19, item 1) |
| C·S16 Marker | The indicator fades in like the game's marker. | no cell | — | look and lifetime by eye (S16-19) |
| C·S16 Marker | The indicator disappears on arrival. | s16-orders-open, -spell · `orders marker:` ("gone after arrival") | pass 4/4 | lifetime by eye (S16-19) |
| C·S16 Marker | The indicator disappears on Stop or a new order. | no cell | — | lifetime by eye (S16-19) |
| C·S16 Marker | The height guide is unchanged while aiming. | no s16 cell; Sprint 15 aim lines in s15-direct-open (regression) | s15-direct-open: FA pass; CotW fail ("Sprint 15 evidence: missing touchdown") | visual judgement (general) |
| C·S16 Low doorways; M·S16 Low passages | A whole course is one order with one price covering descents, climbs, landing and walk, and it is charged as quoted. | s16-passage-turn, s16-passage-turn-off · `passage door:`; s16-indoor, -spell · `indoor arch turn:` | door: pass 4/4 (pilot on and off); arch turn: pass 1/4 (CotW W), not shown 3/4 (turn-based start held) | — |
| C·S16 Low doorways; C·Indoors | The flyer descends before a low opening, passes it low and climbs back toward the asked height. | s16-indoor, s16-indoor-spell · `indoor arch:` (exploration); `indoor arch turn:` (turn-based) | arch: pass 4/4; arch turn: see the row above | — |
| C·S16 Low doorways | If the opening is too close to glide down to, the flyer first descends in place. | s15-hover-read · `save: high route planned` (palace chandelier, "descends here") | pass 2/2 | — |
| C·S16 Low doorways; C·Indoors | If even the lowest hover does not fit, the flyer flies to the near side, lands and walks through. | s16-indoor, -spell · `indoor doorway:` (exploration); s16-passage-turn, -off · `passage door:` (turn-based) | doorway: pass 4/4; door: pass 4/4 | — |
| C·S16 Low doorways; C·Indoors | After landing to walk, the flyer stays on the ground. | s16-indoor, -spell · `indoor doorway:` (landed state after the walk) | pass 4/4 | — |
| C·S16 Low doorways; C·Indoors | With no room before the opening, the flyer lands where it is and walks through. | s16-passage-turn, -off · `passage pictured:` | fail 4/4 (the game interrupts the walk 0.56 m short; a product failure) | — |
| C·S16 Low doorways | The combat log says what the course did. | s16-indoor · `indoor arch:` (reads the course notice from the combat log); s16-attack-indoor · `attack indoor doorway:` (passage log recorded) | pass 4/4 each | legibility by eye (general) |
| C·S16 Low doorways | Stop ends the course where it is. | s16-passage-turn, -off · `passage stop:` | pass 4/4 | — |
| C·S16 Low doorways | A new order given while still airborne replaces the course. | s16-passage-turn, -off · `passage redirect:` | pass 4/4 | — |
| C·S16 Low doorways | During the walk a click is the game's own move. | no cell | — | — |
| C·S16 Low doorways; M·S16 Low passages | The climb back reaches the asked height where the room allows. | s16-indoor, -spell · `indoor arch:` ("climbs back where it can") | pass 4/4 | — |
| C·S16 Low doorways; M·S16 Low passages | (Q2 as answered, Sprint 17) The climb back goes as high as the passage allows, which can be a little under the asked height; the flyer crosses in one order without landing, and one Page Up press afterwards reaches the limit. The centimetre rule moved to NATIVE-CONTRACT. | s16-indoor · `indoor sill:` and s16-passage-turn-off · `passage sill:` (one order, no landing, arrival; the climb-key press is still to add to the cell, R32) | not run at `b71c642` in this form | — |
| C·S16 Low doorways; M·S16 Low passages | At the indoor limit across a sill or ramp, the flyer keeps the lower height to the end. | s16-indoor, -spell · `indoor sill:` (exploration); s16-passage-turn-off · `passage sill:` (turn-based) | indoor sill: fail 4/4 (FA and CotW, W and S); passage sill: FA fail, CotW pass | — |
| C·S16 Clicks/attacks | A default-controls click is held at a low opening for a descent or landing, then goes on. | no cell | — | — |
| C·S16 Clicks/attacks; M·S16 Approaches | An approach to attack or cast (Acid Splash) beyond a low doorway descends, then goes on. | s16-attack-indoor, -spell · `attack indoor doorway:`; s16-attack-indoor-cap, -cap-spell · `attack indoor doorway high:` | doorway: pass 4/4; doorway high: not shown 4/4 (the approach cast without needing a hold) | real mouse indoors (S16-10) |
| C·S16 Clicks/attacks | Formation members following a move are held at a low opening. | no cell | — | — |
| C·S16 Clicks/attacks; M·S16 Approaches | That descent costs what a height key would, and the combat log names it. | s16-attack-indoor, -spell · `attack indoor doorway:` (extra spend must be a reported descent or landing) | pass 4/4 | — |
| C·S16 Clicks/attacks | A second, lower opening on the same move lowers the flyer again. | no cell | — | — |
| C·S16 Clicks/attacks | Such a move does not climb back; the flyer stays lower. | no cell (`attack indoor doorway:` records the height after but does not judge it) | — | — |
| C·S16 Clicks/attacks | A scripted or AI move is not adapted and stops at the opening. | r01-floor-guard · `floor:` ("native unforced move") | pass 2/2 | — |
| C·S16 Click beside | Clicking beside a flyer that is still travelling makes a short move there. | no cell | — | physical input (general) |
| C·S16 Indoor heights | A height drag indoors stops at the highest fitting height with a quiet "indoor limit" label. | s16-indoor, -spell · `indoor cap:` | pass 4/4 | physical input (general) |
| C·S16 Indoor heights | The label reads "· overhead" under a beam or chandelier. | no cell (S16-14: changed support not run) | — | — |
| C·S16 Indoor heights | Reversing off the limit responds at once. | s16-indoor, -spell · `indoor cap:` | pass 4/4 | — |
| C·S16 Indoor heights | Page Up stops at the same limit. | s16-indoor, -spell · `indoor key:` | pass 4/4 | — |
| C·S16 Indoor heights | The controller and formation members use the same limit. | no cell (S16-14: controller and mixed slots not run) | — | physical controller (general) |
| C·S16 Indoor heights | The limit is the same one the route check uses. | s16-indoor, -spell · `indoor order:` (the capped order flies with no clearance refusal) | pass 4/4 | — |
| C·S16 Teleports | Dimension Door keeps a flyer's height above a same-level destination. | s16-teleport-open, -spell · `teleport level:` | pass 4/4 | — |
| C·S16 Teleports | It also keeps the height over a higher or lower destination floor. | s16-teleport-open, -spell · `teleport floor:` | pass 4/4 | — |
| C·S16 Teleports | The party form keeps an airborne companion's height. | s16-teleport-open · `teleport party:` (Wings only) | pass 2/2 | — |
| C·S16 Teleports | Shift (with Call of the Wild) keeps the flyer's height at the destination. | s16-teleport-open, -spell · `teleport shift:` | CotW fail 2/2 (arrives 4.78 m from the pin); FA not applicable (no blueprint) | — |
| C·S16 Teleports | The arrival stays within the destination floor's headroom. | s16-indoor, -spell · `indoor teleport:` | fail 4/4 (not shown: the indoor hit test returns no walkable point) | — |
| C·S16 Teleports; C·Direct | Aiming a teleport, Ctrl pins the floor point and vertical mouse motion sets the arrival height. | s16-teleport-open, -spell · `teleport pinned:` | pass 4/4 | height by hand (S16-21) |
| C·S16 Teleports | The same green guide and the game's indicator show the aimed point. | no cell | — | height by hand (S16-21); visual judgement |
| C·S16 Teleports | The cast goes to the pinned point, not to where the pointer moved. | s16-teleport-open, -spell · `teleport pinned:` | pass 4/4 | — |
| C·S16 Teleports | Releasing Ctrl keeps the height and pin until the pointer moves over 6 px. | no cell | — | physical input (general) |
| C·S16 Teleports | The wheel stays the camera's during teleport aiming. | no cell | — | physical input (general) |
| C·S16 Teleports | The chosen point stays within the spell's range counted in 3D. | s16-teleport-open, -spell · `teleport range:` | FA pass 2/2; CotW not shown 2/2 (the pin never took) | — |
| C·S16 Teleports | Escape leaves the targeting and the chosen height. | s16-teleport-open, -spell · `teleport escape:` | pass 4/4 | — |
| C·S16 Teleports | Scripted moves and cutscenes stay the game's own and are not followed as teleports. | s16-teleport-open, -spell · `teleport control:` | pass 4/4 | — |
| C·S16 Real time; C·Support | Flyers stay airborne when real-time combat starts. | s16-realtime-open, -spell · `realtime entry:` | pass 8/8 | — |
| C·S16 Real time; C·Support | Flyers stay airborne when switching combat modes. | s16-realtime-open, -spell · `realtime modes:` | pass 7/8; 1 CotW S run not shown (takeoff pending) | — |
| C·S16 Real time; C·Support | Real-time flight orders fly and take game time, not turn movement. | s16-realtime-open, -spell · `realtime order:` | pass 8/8 | — |
| C·S16 Real time; C·Support | Real-time height changes (landing, takeoff) work in combat. | s16-realtime-open, -spell · `realtime takeoff:` | pass 7/8; 1 CotW S run not shown | — |
| C·S16 Real time; M·S16 Real-time rounds | An order pays its turn-based price in time: 2 m forward and 4 m up take as long as 8 m. | s16-realtime-open, -spell · `realtime pace:`; s16-configs-open · `configs pace:` (pilot off) | realtime pace: unstable, 5/8 (on 3 runs the Ctrl climb never took); configs pace: pass 2/2 | — |
| C·S16 Real time; M·S16 Real-time rounds | With the pilot on, each flyer is judged once per 6 s round (hover DC 15, slow DC 10). | s16-realtime-open, -spell · `realtime rounds:` | pass 8/8 | — |
| C·S16 Real time; C·Support; M·S16 | Real-time sharp turns and steep climbs are checked; a new order is judged from the moving heading. | no cell | — | — |
| C·S16 Real time; M·S16 | A hovering, idle flyer turns freely in real time. | no cell | — | — |
| M·S16 Real-time rounds | Each real-time order rolls one check for its hardest maneuver. | no cell | — | — |
| M·S16 Real-time rounds | The round clock stands still while paused or turn-based. | no cell | — | — |
| C·S16 Real time; M·S16 | A failed maneuver stays locked until a round completes; switching modes does not reset it. | s16-orders-open, -spell · `orders lockout:` | fail 4/4 (not shown: the clicks went to a group of two) | — |
| C·S16 Real time | The party AI may attack with an idle flyer that has a target. | recorded in `realtime order:` with a walker control, not judged | no judged cell | — |
| C·S16 Wing hits; M·S16 Winged damage; M·Sources | With the pilot on, a Wings flyer makes one DC 10 Fly check per damaging hit. | s16-winghit-open · `winghit high:`, `winghit success:`; s16-realtime-open · `realtime winghit:` | pass 2/2; realtime winghit: pass 4/4 | — |
| M·S16 Winged damage | One damaging event rolls once, all its components together. | s16-winghit-open · `winghit dedupe:` | pass 2/2 | — |
| C·S16 Wing hits; M·S16 | A failed check drops the flyer 10 ft, spending no movement. | s16-winghit-open · `winghit high:` (5 m to 1.952 m) | pass 2/2 | — |
| M·S16 Winged damage | The drop provokes no attack of opportunity. | no cell | — | — |
| C·S16 Wing hits; M·S16 | A drop that would go below 0.5 m is a safe touchdown. | s16-winghit-open · `winghit low:` | pass 2/2 | — |
| C·S16 Wing hits; M·S16; F·Intro | A flyer bound to the Fly spell is exempt, whatever Wings it also has. | s16-configs-open · `configs both:` | pass 2/2 (S16-09) | — |
| M·S16 Winged damage | Zero damage rolls nothing. | s16-winghit-open · `winghit zero:` | pass 2/2 | — |
| M·S16 Winged damage | With the pilot off, a hit rolls nothing (implied by "with the pilot on"). | s16-winghit-open · `winghit off:` | pass 2/2 | — |
| M·S16 Winged damage | Failing by five or more has no further effect. | no cell | — | — |
| M·S16 Winged damage | Travel under way ends, settled for what it earned. | no cell | — | — |
| C·S16 Leaving an area | Heading for an exit, flyers descend to 0.5 m while walking on toward it. | s16-gather, s16-gather-open · `gather carried:` | not shown 4/4 (tavern flyers never airborne; open-sky exit command starts no move) | — |
| C·S16 Leaving an area | Flyers that cannot hover lower land instead. | no cell | — | — |
| C·S16 Leaving an area | The exit waits for descents at most 6 s of game time; a pause never runs it out. | no cell | — | — |
| C·S16 Leaving an area; M·S16 Deadlines | A pause never runs out a passage descent or landing, a held approach or a teleport arrival. | s16-indoor, -spell · `indoor doorway:` (10 s pause in the landing); s16-teleport-open, -spell · `teleport pinned:` (10 s pause); s16-attack-indoor-cap, -cap-spell · `attack indoor doorway high:` (pause inside the hold) | doorway: pass 4/4; pinned: pass 4/4; doorway high: not shown 4/4 | — |
| C·S16 Formation | Formation members show the game's green indicator at their own aerial endpoints. | no cell | — | look by eye (general) |
| C·S16 Formation; M·S16 Low passages | Formation members follow a planned course through low openings, out of combat only. | no cell | — | — |
| M·S16 Low passages | A spell flyer's course landing is priced at the spell's descent share. | no cell (the turn-based passage cells use Wings) | — | — |
| M·S16 Approaches | Under the pilot an approach is the game's own move: unpriced and with no turn check. | s16-attack-open, -spell · `attack approach:`; s16-attack-cells-open · `attack explicit:`; s16-attack-indoor · `attack indoor low:`; s16-attack-indoor-cap · `attack indoor cap:` (approach at height and one cast) | approach: pass 4/4; explicit: pass 2/2; low: pass 4/4; cap: pass 4/4 | real mouse indoors (S16-10) |
| C·Stuck 1 | Stop ends a real-time flight order. | s16-realtime-open, -spell · `realtime stop:` | fail 8/8 on `b71c642`; Sprint 17 run `s17-a` showed the movement after Stop is the party AI's attack, not the order (cell corrected in Sprint 17) | — |
| C·Stuck 1 | Stop during a course's landing: the flyer lands where it is and nothing follows. | s16-passage-turn, -off · `passage stop landing:` | pass 4/4 | — |
| C·Stuck 1 | Stop ends a course's walk. | no cell | — | — |
| C·Stuck 1 | Stop ends a native move Flight is holding for a low passage. | no cell | — | — |
| C·Stuck 2 | End lands the selected characters. | no Sprint 16 cell (earlier sprints' landing cells) | — | — |
| C·Stuck 3 | Disabling Flight during a course stops it; enabling it again leaves Flight active. | s17-lifecycle · `lifecycle disable:` | not run (Sprint 17 cell) | — |
| C·Stuck 3 | Disabling ends held moves, the exit gather and teleport pins, and resets real-time speed, lockouts and wing-hit landings. | no native cell | — | — |
| C·Stuck 4 | A save is refused while a flyer travels or lands, or in combat with a flyer aloft; nothing is written. | no Sprint 16 or 17 cell | — | — |
| C·Stuck | An airborne character's attack or spell whose approach ends unused says why. | s17-attack-repeat-open · `attack repeat told:` | not run at `b71c642` (Sprint 17, R31) | — |
| C·Stuck | The party AI's own attack in real-time combat does not end a takeoff or height change the player ordered; a takeoff stopped below the lowest hover lands and says so. | s16-realtime-spell-open · `realtime takeoff:` | not run at `b71c642` (added in Sprint 17 after the takeoff failed in 2 of 8 frozen spell runs; cause named in run 20261224T154831Z) | — |
| F·Intro | The Sprint 16 candidate keeps every Fly spell rule. | s13-fly-descent-open, s13-fly-descent-turn-open (regression); s15-turn-spell-open, s15-turn-spell-pilot-open | descents: pass 2/2 each; S15 spell turns: fail 2/2 each ("Sprint 15 evidence: unverified combat reversal") | — |
| F·Intro | Spell flyers get planned courses through low passages. | s16-indoor-spell · `indoor doorway:`, `indoor arch:`, `indoor arch turn:`, `indoor sill:` | doorway and arch: pass 2/2; arch turn: not shown 2/2; sill: fail 2/2 | — |
| F·Intro | Spell flyers get teleport arrival heights. | s16-teleport-spell-open · `teleport pinned:`, `teleport level:`, `teleport floor:` | pass 2/2; CotW also fails `teleport range:` (not shown) and `teleport shift:` | height by hand (S16-21) |

## Statements with no cell and no owner check

Each of these rows has no native cell and no named owner check (owner column "—"):

1. A real change of price, risk or route asks for one more click. No s16 cell; the nearest Sprint 15 cell fails.
2. The Fly check is untrained, with no Mobility ranks.
3. During a course's walk, a click is the game's own move.
4. (Removed in Sprint 17: the centimetre rule moved to NATIVE-CONTRACT; the player rule is in the table above.)
5. A default-controls click is held at a low opening.
6. Formation members following a move are held at a low opening.
7. A second, lower opening lowers the flyer again.
8. A held native move does not climb back afterwards.
9. The "· overhead" label.
10. Real-time turns and steep climbs are checked from the moving heading.
11. An idle hovering flyer turns freely in real time.
12. Each real-time order rolls one check for its hardest maneuver.
13. The round clock stands still while paused or turn-based.
14. The party AI may attack with an idle flyer. This is only recorded, not judged.
15. A wing-hit drop provokes no attack of opportunity.
16. Failing a wing-hit check by five or more has no further effect.
17. A wing hit ends travel under way and settles what it earned.
18. Flyers that cannot hover lower land at an exit.
19. The exit waits at most 6 s of game time, and a pause never runs it out.
20. Formation members follow planned courses, out of combat only.
21. A spell flyer's course landing is priced at the spell's descent share.
22. Stop ends a course's walk.
23. Stop ends a held native move.
24. End lands the selected characters. There is no Sprint 16 cell.
25. Disabling Flight clears holds, the gather, teleport pins, real-time speed, lockouts and queued wing-hit landings.
26. A save is refused while a flyer moves or is aloft in combat.

Some rows have no cell and rely only on an owner check:

- The marker fades in like the game's marker.
- The marker disappears on Stop or a new order.
- The teleport guide and the game's indicator show the aimed point.
- The defaults click: both options off gives the game's own move.
- These rows have only the general physical-input or controller check:
  - a click beside a moving flyer makes a short move;
  - releasing Ctrl keeps the teleport pin until the pointer moves over 6 px;
  - the wheel stays the camera's;
  - the controller and formation members use the indoor limit;
  - formation members show indicators at their endpoints.

## Cells with no document statement

These are s16-* and s17-* checks whose behaviour no player document states:

- s16-attack-open · `attack in range:`. An enemy in range is cast at without moving.
- s16-attack-cells-open:
  - `attack stop:` is Stop during an open-sky approach. C·Stuck covers only a move held for a low passage.
  - `attack moving:` (fails 2/2, a 0.1.5 fault).
  - `attack spent:` (fails 2/2, a 0.1.5 fault).
  - `attack weapon:`, `attack death:` and `attack grounded:`.
- s16-bounce-open · `bounce measured:`, `bounce steady:` (item 2). No player document states the bounce change. HOVER-POSE
  said "the pelvis stays exactly where the animation puts it", which the Sprint 16 pelvis averaging contradicted (corrected
  in Sprint 17).
- s16-realtime-open and -spell:
  - `realtime pause:`, a paused order replaced.
  - `realtime own:`, the flyer's own attack and spell.
  - `realtime exit:`, airborne when combat ends.
  - `realtime expiry:` and `realtime dispel:`, the spell ending in real time. FLY-SPELL states the general rule only.
- s16-teleport-open and -spell · `teleport next:`, a legal height order after the relocation.
- s16-passage-turn and -off · `passage unaffordable:`. The CONTROLS Sprint 16 text never says an unaffordable course is
  refused. The general "a refusal spends nothing" covers it only indirectly.
- s16-gather and s16-gather-open:
  - `gather ordinary:`, no gather on an ordinary move. It is unstable (FA open fail).
  - `gather cancelled:`, a cancelled exit transitions nothing.
- s17-lifecycle:
  - `lifecycle selection:`, `lifecycle pause:`, `lifecycle wings off:`, `lifecycle combat:` and `lifecycle unconscious:`.
  - C·Stuck names the scenario and only its `lifecycle disable:` cell. None of the other outcomes is stated for players.
- s17-cost-open · `cost measured:`, `cost hover idle:`. No document states a per-frame cost.

Notes:

- The evidence page's item-9 status says the exploration sill fails "on Flight alone". Its results table shows
  `indoor sill:` failing on all four runs, Call of the Wild included.
- The harness has been corrected since `b71c642`: `71d6448` (lockout), `e24aa1d` (configs pilot off) and `de08d1e`
  (`gather exit setup:`). Sprint 17 reruns of those cells may change the "not shown" entries above.
