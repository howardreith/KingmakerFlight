# Sprint 06 evidence: hover stance, 0.5 m takeoff, aerial aiming, no panel

Final candidate: commit `683a7d5` (the tested head of PRs #14 to #17; the last product change is `a79311b`), product DLL
SHA-256 `4552a40961e11523675318dd650bd060ac53884282db4c83d502017225734419`. Every run below was made from a clean
checkout of the commit named for it, in the isolated copy, with a clean restoration (no owner-state difference) and the
reservation released. Evidence kinds are those of `docs/VALIDATION.md`: nothing here is physical input, and how the
stance and the markers read to the eye is the owner's judgment (`PLAYTEST.md`).

## Offline gate

`scripts/Test.ps1` on `683a7d5` (and before it on `eceb810`): unit tests 344 of 344, build-input self-tests 7 of 7,
runtime-transaction self-tests 79 of 79; gate passed.

## Native runs on the final candidate

Runs on `eceb810` unless a cell says otherwise; "n of n" is the scenario's own checks, and every run listed as passed
also passed its transaction verdict. `683a7d5` is `eceb810` plus two harness-only corrections (below); its product DLL
is byte-identical (`4552a409…`), and it is the head the candidate ZIP was rebuilt from.

| Scenario | Flight alone | Flight + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| `s05-source-stack` | `20261210T022539Z` 13 of 13 | `20261210T025035Z` 13 of 13 |
| `s05-toolbar-open` | `20261210T022716Z` 21 of 21 | `20261210T025232Z` 21 of 21 |
| `s05-aim-open` | `20261210T022940Z` 31 of 31 | `20261210T025517Z` 30 of 31 **failed** (see below); again on `683a7d5`: `20261210T032749Z` 31 of 31 |
| `s06-aim-marker-open` | `20261210T023324Z` 15 of 15 | `20261210T025928Z` 15 of 15 |
| `s05-transition-open` | `20261210T023515Z` 9 of 9 | `20261210T030142Z` 9 of 9 |
| `s03-hover-open` | `20261210T023649Z` 18 of 18 | `20261210T030343Z` 18 of 18 |
| `s03-hover-unload` | `20261210T023829Z` 6 of 6 | `20261210T030552Z` 6 of 6 |
| `s06-pose-bodies-open` | `20261210T023905Z` 9 of 9; again on `683a7d5`: `20261210T033304Z` 9 of 9 | `20261210T030706Z` 8 of 9 **failed** (see below); again on `683a7d5`: `20261210T032542Z` 9 of 9 |
| `s04-ui-panel-open` | `20261210T024053Z` 21 of 21 | `20261210T030923Z` 21 of 21 |
| `s06-panel-hidden-open` | `20261210T024238Z` 11 of 11 | `20261210T031135Z` 11 of 11 |
| `s02-movement-open` | `20261210T024351Z` 16 of 16; again on `683a7d5`: `20261210T033200Z` 16 of 16 | `20261210T031345Z` 15 of 16 **failed** (see below); again on `683a7d5`: `20261210T032405Z` 16 of 16 |
| `s06-takeoff-open` | `20261210T024506Z` 24 of 24 | `20261210T031601Z` 24 of 24 |
| `s04-gamepad-open` | `20261210T024653Z` 22 of 22 | `20261210T031849Z` 22 of 22 |
| `s03-source-play` | `20261210T024840Z` 17 of 17 | `20261210T032108Z` 17 of 17 |
| `s01b-controls` | `20261210T024944Z` 16 of 16 | `20261210T032232Z` 16 of 16 |

Stack identity, measured at each launch: game assembly `3b6450ff…` (the qualified 2.1.7 build), Unity Mod Manager
0.33.0.0 as installed in the copy, Harmony12 1.2.0.1 (`aa1cd483…`); Call of the Wild 1.14.4c-2.1, assembly
`4ebf8e1e…`, copied read-only from the owner's installation (266 files, manifest `584a8a34…`). 35 runs in all on these
two commits: no owner-state difference, every reservation released.

**The three failed runs, all with Call of the Wild, and what they were:**
- `20261210T030706Z-s06-pose-bodies-open` (8 of 9): a harness expectation. The scenario required the recruited ranger
  to arrive without an armour item, as she does on Flight alone; with Call of the Wild she arrives in her blueprint's
  studded leather. The stance itself passed on her in that run (posed, legs hanging at 0.5 m and 3 m, released on
  landing). The check now accepts whatever she arrives in, as long as it is not the robe. Rerun: 9 of 9 on both stacks.
- `20261210T031345Z-s02-movement-open` (15 of 16): a harness read. The landing was accepted, charged 0.246 s (0.5 m) by
  the product and by the engine, and left the flyer grounded and released, exactly as on Flight alone; the scenario then
  computed the expected charge from the flyer's speed a second later, when the flyer lay prone in the Grease it had
  landed in. The speed is now read with the command. Rerun: 16 of 16 on both stacks. (This scenario had never been run
  with Call of the Wild before this sprint.)
- `20261210T025517Z-s05-aim-open` (30 of 31): not a harness defect, and not new. The check gives the turn exactly the
  order's quote plus one millimetre of movement. The native walk around the gap was charged 5.011 m for a previewed
  route of 5.004 m (7 mm over), so 0.994 m was left for the 1 m climb on arrival and the climb was refused, cleanly
  ("not enough movement left"; the move stands, nothing else changed). In the 20 earlier passing runs of this check since
  Sprint 05 the walk was charged between 1 cm and 13 cm *under* its route. The movement accounting was not changed in
  this sprint. Rerun `20261210T032749Z`: 31 of 31. See the limits.

Input tiers: clicks on the Wings icon and on the diagnostic panel are the game's UGUI events on the real buttons; the
Shift aim is the product's own per-frame input read, injected; key commands are the controls' own command (key
delivery itself is `s01b-controls`, window messages to the game's window); gamepad presses are injected Rewired action
reads. No physical mouse, keyboard or controller was used.

## What was measured

**The stance** (`s03-hover-open`, run `20261210T023649Z`; one body, a man in scale mail with flail and shield):

| Phase | Thighs from straight down | Knee bend | Feet trail the hips | Lowest foot bone above the ground | Drawn up |
|---|---|---|---|---|---|
| Grounded idle (the game's own stance, for comparison) | up to 19° | 23° to 26° | one foot 8 cm ahead | on the ground | n/a |
| Hover idle at 0.5 m | at most 7.6° | 14° and 23° | 5 to 7 cm | 0.42 m | no |
| Hover idle at 3 m | at most 7.6° | 14° and 23° | 5 to 7 cm | 2.89 m | no |
| Travel at 0.5 m with the sweep fully in (20 and 30 frames) | at most 6.7° | 16° and 25° | 20 to 22 cm | 0.34 m | no; feet from hips 0.0 cm and leg bones 0.0° apart across the frames: no walk cycle |
| Attack at 0.5 m in turn-based combat (19 frames while the attack ran) | at most 23° | up to 91° in the lunge | up to 25 cm | 0.09 m | up to 0.76 of the limit: the lunge lowers the hips to 0.34 m above the unit |
| After landing | the game's own stance again: all six leg bones hold the animator's rotations on 5 of 5 frames | | | on the ground | n/a |

The takeoff itself reached 0.5 m (no descent was needed), the stance blended in over 0.3 s without a jump, switching it
off and on changed no position, carrier bit, reach decision or movement charge, and the unload (`s03-hover-unload`)
gave the legs back to the animator's own rotations.

**Other bodies** (`s06-pose-bodies-open`, run `20261210T023905Z`): the fixture's man in scale mail, a female
pregenerated ranger in the outfit she arrives in, the same woman in a robe (`ArbitersRobeItem`), and a male pregenerated
sorcerer in the same robe. Each was posed by Flight's own rig at 0.5 m and at 3 m with the same measurements as above
(thighs at most 7.6°, knees 14° and 23°, nothing drawn up) and released on landing. These are the game's standard
humanoid bodies; no other race, size or shape is claimed.

**The takeoff** (`s06-takeoff-open`, `s05-toolbar-open`, `s04-ui-panel-open`, `s04-gamepad-open`, `s01b-controls`,
`s02-movement-open`): 0.5 m by the Wings icon (also with the Wings off), the key command, the keys, the panel and the
gamepad; free out of combat; in turn-based combat quoted and charged 0.5 m (1.6 ft), accepted with 0.75 m left, and
refused with 0.25 m left with nothing charged, written, placed or owned.

**The aim** (`s06-aim-marker-open`, `s05-aim-open`, `s05-transition-open`): out of combat the route line has no points
while the footprint, the vertical cue and the endpoint marker are drawn (read from the line renderers), the label is
beside the endpoint and on screen, and the hidden route is flown (around a gap in the navmesh, within 0.5 m of it). The
confirmation marker stays at the aerial endpoint while the order runs and goes with it, at once on Stop and on a
selection change, and with every preview object inside an area unload. In turn-based combat the route line follows the
route point for point and the order spends no more than its quote.

**No panel** (`s06-panel-hidden-open`): on the ground with Wings, hovering, aiming, moving and landed, the panel is not
shown, not built, and the game's UI raycast where it used to be hits nothing of Flight's. The diagnostic option shows
and hides it without changing the flight, and saving it through the mod manager's callback wrote its value.

## Stills and clips (for visual acceptance)

All from the final candidate's Flight-alone runs. Stills are JPEG crops of the game's own screenshots; clips are the
scenario's GIFs (252 colours).

| File | Shows |
|---|---|
| `pose-01-grounded-idle.jpg` | Grounded idle, for comparison |
| `pose-02-hover-0.5m.jpg`, `clip-02-hover-idle.gif` | Hover idle at 0.5 m |
| `pose-03-hover-3m.jpg`, `clip-02b-hover-idle-3m.gif` | Hover idle at 3 m |
| `pose-04-travel-away.jpg`, `pose-04-travel-toward.jpg`, `clip-04-hover-travel.gif` | Travel at 0.5 m, away from the camera and back |
| `pose-05-attack-windup.jpg`, `pose-05-attack-lunge.jpg`, `clip-05-hover-attack.gif` | A melee attack at 0.5 m in turn-based combat; in the lunge the legs are drawn up for clearance |
| `pose-06-before-landing.jpg`, `pose-06-landed.jpg`, `clip-06-landing-grounded.gif` | The hover, then landed |
| `clip-01-grounded-idle.gif`, `clip-03-hover-pose-off.gif` | Grounded idle; the hover with the stance switched off (the animator's legs), for comparison |
| `body-female-own-outfit-0.5m.jpg`, `-3m.jpg` | A woman (pregenerated ranger) in her own outfit |
| `body-female-robe-0.5m.jpg`, `-3m.jpg`; `body-male-robe-0.5m.jpg`, `-3m.jpg` | The same woman, and a man, in a robe |
| `../s05/aim-a01-preview-climb-move.png` and `aim-after-a01-same-camera-as-s05.jpg` | Before and after, the same aim at the same camera position: the route from the flyer is gone |
| `aim-m01-out-of-combat-preview.jpg` | Out of combat in the open: footprint ring, vertical cue, endpoint marker, label; no route |
| `aim-m02-out-of-combat-confirmation.jpg` | The confirmation marker at the aerial endpoint while the flyer is on its way |
| `aim-m03-out-of-combat-around-the-gap.jpg` | The aim across the gap in the navmesh (the spot is under trees: see the limits) |
| `aim-m04-out-of-combat-refused.jpg` | A point without a route, drawn refused (under trees too) |
| `aim-m05-turn-based-preview.jpg`, `aim-a02-turn-based-refused.jpg` | Turn-based combat: the route is still drawn, with the cost; a refused plan in red |
| `panel-p01` to `panel-p07` | No panel on the ground, hovering, aiming, moving and landed; the diagnostic option on and off |

## Limits and things seen

- **Physical input and the eye.** No physical mouse, keyboard or controller was used, and no automated check judges how
  the stance or the markers look. Both are the owner's signoff (`PLAYTEST.md`).
- **The owner's three review screenshots** named in the sprint brief were not on the test machine; the work followed the
  brief's written description of them.
- **A turn-based order quoted to the millimetre** (found by the failed aim run above; behaviour unchanged since Sprint
  05): the native walk can be charged up to about a centimetre more than the previewed route. If the turn has exactly the
  quoted movement and no more, the climb on arrival can then be refused; the move is made and nothing else changes. A
  later rules sprint should decide whether the quote carries a small margin or the arrival climb is settled against the
  approved quote.
- **Markers and foliage.** The footprint, the vertical cue and the endpoint marker are drawn in the world and are hidden
  by anything in front of them, as the Sprint 05 route was. Under tree canopy the game shows the character as a blue
  silhouette while the marker is mostly hidden (`aim-m03`, `aim-m04`); the label is always drawn. Drawing the marker
  through scenery is possible but is a design choice (it would also show through walls and hills); not done here.
- **The stance.** One fold amount for both legs; the clearance is solved for the full stance, not during the 0.3 s
  blend; past full fold (hips within about half a metre of the ground at 0.5 m, not seen) the 5 cm is no longer met; the
  legs' twist and the ankles take their reference from the first frame the stance can pose, so a takeoff in mid-stride
  keeps that stride's ankle pitch for the flight; no added body lean and no idle bob. Bodies flown: the game's standard
  human man and woman, scale mail, the woman's own outfit and one robe. Other races, sizes, polymorph shapes and the
  inventory doll are not covered.
- **Takeoff.** The panel's and the gamepad's grounded takeoff in turn-based combat is covered by unit tests only (their
  takeoff is measured natively out of combat). A character whose Wings have no icon was not flown natively this sprint;
  its path (PageUp, the aim, End) is the key and aim path measured with the Red Draconic Wings.
- **Keys.** The cost text in a key's turn-based message is covered by a unit test of the wording, not natively (the key
  scenario runs out of combat).
- **The controller overlay** is unchanged: in the game's gamepad mode the panel is shown for a selected Wings character
  with its hint, not only while flight mode is open. The brief can be read more strictly; see PR #17.
- **Not in this sprint, by the brief:** Fly checks, hover and turn checks, minimum forward movement, wing damage,
  collision, wind, falling. Airborne save and load is still unsupported.
