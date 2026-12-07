# Sprint 04 evidence: the flight panel

Native run `20261207T230731Z-s04-ui-panel-open`:
- **Where:** the isolated copy, in the qualified open area.
- **Product:** head `353a0b8`, DLL SHA-256 `989b90f73d55ab30bd20db280a04b4e5c828bd7982a332975008839f0df6662c`.
- **Verdict:** 16/16 checks, clean restoration.
- **Character:** the fixture's human ("Flight Tester"), given the vanilla Red Draconic Wings in the copy. The game names
  the toggle "Wings".

| Screenshot | What it shows |
|---|---|
| `panel-01-panel-discovered.png` | The selected flyer with Wings on: the panel appears, says "Wings: can fly." and offers Take off. Before the Wings it was hidden. |
| `panel-04-climb-refused.png` | Turn-based, the flyer's turn, at 3.0 m with 11.4 ft of movement left: a planned climb to 7.0 m is shown refused in red with the reason. Confirm refused it and spent nothing. |
| `panel-05-climb-recovered.png` | After Lower: a climb to 6.0 m that "Costs 9.8 ft of movement; 11.4 ft left this turn". Confirm spent exactly that. |
| `panel-06-landing-shown.png` | The next turn, at 6.0 m: "Landing: Costs 19.7 ft of movement; 40 ft left this turn." |
| `panel-07-landed.png` | Landed, 19.7 ft spent, 20.3 ft left. The panel shows the grounded flyer again. |

## Input
- **Kind:** all 13 panel actions in this run reached their buttons through each button's own click handler. The game
  window did not hold the foreground, and Windows refused to bring it forward, so the harness posted no mouse event.
- **Mouse path:** the harness's mouse path calibrates against Unity's pointer position and posts the move, press and
  release as window messages. It is implemented but was not exercised in this run.
- **Click-through:** the check that no panel click issued a move order (counted at dispatch) is meaningful only for real
  mouse clicks. It is therefore not yet evidence that a mouse click on the panel never reaches the world.

## Observation
- **Movement bar fill:** the game's yellow movement line above the action bar matched the panel's "movement left" in
  these screenshots: about a quarter at 11.4 ft, about half at 20.3 ft.
- **Movement bar number:** the bar's number ("29 / 40", "40 / 40") did not follow the movement left. This run does not
  establish what it counts.
