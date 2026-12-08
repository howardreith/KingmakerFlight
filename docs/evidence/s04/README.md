# Sprint 04 evidence: the flight panel

Native run `20261208T034411Z-s04-ui-panel-open`:
- **Where:** the isolated copy, in the qualified open area.
- **Product:** head `436a1e4`, DLL SHA-256 `9566361f6f8ce322e2b3c91d0a831cd1915f06a9050b9735c92de3f3ad02be25`. That is
  the same DLL as `a16e03f`, the last product change: `436a1e4` changed only the harness.
- **Verdict:** 16/16 checks, clean restoration.
- **Character:** the fixture's human ("Flight Tester"), given the vanilla Red Draconic Wings in the copy. The game names
  the toggle "Wings".
- **Earlier pass:** `20261207T230731Z` (16/16) was on `353a0b8`, before Codex rounds 3–9. The screenshots below are
  from the new run.

| Screenshot | What it shows |
|---|---|
| `panel-01-panel-discovered.png` | The selected flyer with Wings on: the panel appears, says "Wings: can fly." and offers Take off. Before the Wings it was hidden. |
| `panel-04-climb-refused.png` | Turn-based, the flyer's turn, at 3.0 m with 11.2 ft of movement left: a planned climb to 7.0 m is shown refused in red with the reason. Confirm refused it and spent nothing. |
| `panel-05-climb-recovered.png` | After Lower: a climb to 6.0 m that "Costs 9.8 ft of movement; 11.2 ft left this turn". Confirm spent exactly that. |
| `panel-06-landing-shown.png` | The next turn, at 6.0 m: "Landing: Costs 19.7 ft of movement; 40 ft left this turn." |
| `panel-07-landed.png` | Landed, 19.7 ft spent, 20.3 ft left. The panel shows the grounded flyer again. |

## Input
- **Kind:** all 13 panel actions in this run reached their buttons through each button's own click handler.
- **Mouse path:** this time the game window held the foreground, so the harness posted calibrated mouse moves to it
  (client 1920×1080, Unity rendering 1600×900). Unity's pointer stayed at the screen centre (800, 449) after every
  move, so the pointer never reached a button and no press was posted. Each click then fell back to the button's
  handler, and the record says so. In the earlier run the window never got the foreground and no mouse event was
  posted at all.
- **Click-through:** the check that no panel action issued a move order (counted at dispatch) covers the panel's own
  actions. It is not evidence that a real mouse click on the panel never reaches the world. That needs a mouse the game
  actually follows, which is part of the owner playtest.

## Observation
- **Movement bar fill:** in run `230731Z` the game's yellow movement line above the action bar matched the panel's
  "movement left": about a quarter at 11.4 ft, about half at 20.3 ft. This run's screenshots were not measured for it.
- **Movement bar number:** the bar's number ("29 / 40", "40 / 40") did not follow the movement left. Neither run
  establishes what it counts.
