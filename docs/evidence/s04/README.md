# Sprint 04 evidence: the flight panel

Native run `20261208T045029Z-s04-ui-panel-open`:
- **Where:** the isolated copy, in the qualified open area.
- **Product:** head `d1858c8` (after Codex round 14), DLL SHA-256
  `65e17192f2bdf32e1cb0495456887d054e1008d3866f4cdf9a59a00191e8adc1`.
- **Verdict:** 16/16 checks, clean restoration.
- **Character:** the fixture's human ("Flight Tester"), given the vanilla Red Draconic Wings in the copy. The game names
  the toggle "Wings".
- **Earlier passes:** `20261208T034411Z` (16/16, `436a1e4`, after round 9) showed the same numbers.
  `20261207T230731Z` (16/16) was on `353a0b8`, before rounds 3–9. The screenshots below are from the newest run.

| Screenshot | What it shows |
|---|---|
| `panel-01-panel-discovered.png` | The selected flyer with Wings on: the panel appears, says "Wings: can fly." and offers Take off. Before the Wings it was hidden. |
| `panel-04-climb-refused.png` | Turn-based, the flyer's turn, at 3.0 m with 11.2 ft of movement left: a planned climb to 7.0 m is shown refused in red with the reason. Confirm refused it and spent nothing. |
| `panel-05-climb-recovered.png` | After Lower: a climb to 6.0 m that "Costs 9.8 ft of movement; 11.2 ft left this turn". Confirm spent exactly that. |
| `panel-06-landing-shown.png` | The next turn, at 6.0 m: "Landing: Costs 19.7 ft of movement; 40 ft left this turn." |
| `panel-07-landed.png` | Landed, 19.7 ft spent, 20.3 ft left. The panel shows the grounded flyer again. |

## Input
- **Kind:** all 13 panel actions in this run reached their buttons through each button's own click handler. Each
  click's record names why.
- **Mouse path:** for 11 clicks the game window held the foreground, so the harness posted calibrated mouse moves to
  it (client 1920×1080, Unity rendering 1600×900). Unity's pointer stayed at the screen centre after every move, so
  it never reached a button and no press was posted. For the other 2 clicks the window lacked the foreground, so no
  mouse event was posted at all. Every click then fell back to the button's handler, and the record says so.
- **Click-through:** the check that no panel action issued a move order (counted at dispatch) covers the panel's own
  actions. It is not evidence that a real mouse click on the panel never reaches the world. That needs a mouse the game
  actually follows, which is part of the owner playtest.

## Observation
- **Movement bar fill:** in run `230731Z` the game's yellow movement line above the action bar matched the panel's
  "movement left": about a quarter at 11.4 ft, about half at 20.3 ft. This run's screenshots were not measured for it.
- **Movement bar number:** the bar's number ("29 / 40", "40 / 40") did not follow the movement left. Neither run
  establishes what it counts.

# Sprint 04 evidence: the flight panel on a gamepad

Native run `20261208T061908Z-s04-gamepad-open`:
- **Where:** the isolated copy, in the qualified open area, in the game's own gamepad mode.
- **Product:** head `15d0f24` (after Codex gamepad round 6, the last product change), DLL SHA-256
  `28d91b7d684694c10032a1d84976814f7c66aa0d37739cf37c571f8786e0e62c`.
- **Verdict:** 18/18 checks, clean restoration.
- **Earlier passes:**
  - `20261208T053347Z` (18/18, `1573488`), after round 3;
  - `20261208T052415Z` (18/18, `972de1b`), after round 2;
  - `20261208T050942Z` (17/17, `751e981`), before round 2.
- **Preflight probe:** `20261208T044921Z` (see "The game's gamepad layers").

## Input, by kind
| Kind | In this run |
|---|---|
| Physical gamepad | **None.** DATA has no controller, and Rewired saw 0 joysticks. |
| Virtual gamepad | **None possible.** The game's Rewired data defines no custom controllers, and no OS-level virtual pad driver is installed. |
| Injected Rewired action reads | **All 18 flight presses**, the close-while-held sequence counted as one. For each press the harness made the game's Rewired player report the button's action pressed for one frame (`Player.GetButtonDown`/`GetButton`), or held for 0.75 s for the open gesture. Flight's own poll read them. The game's own layers listen for Rewired input events and never saw these reads. |
| Game binding invoked by the harness | **1.** The console UI's "Get Ready for Battle" window (`CombatStartScreen`) holds turn-based combat until A is pressed. The harness called that window's own Confirm binding with an empty event. A player presses A there. |
| Direct API exercise | **0.** |
| Harness setup, not input | The harness selected the flyer (`SelectUnit`), walked it to use up its movement (`UnitMoveTo`), and spawned and started the encounter. |

## What the run shows
- **Opening:** holding D-pad right opened flight mode. Flight's layer became current, and the game's in-game layer
  (`InGameMainInputContext`) was unbound while it was open, so the game's own D-pad and face-button actions stood
  aside.
- **Out of combat:** D-pad up planned a free takeoff to 3.0 m, and A took off. D-pad up then planned a climb, and B
  cancelled it with nothing changed. B with nothing planned closed flight mode. The game's in-game layer was then
  current and bound again, and Flight ignored D-pad up, Y and a short tap of D-pad right.
- **Closing while holding:** holding D-pad right reopened flight mode, and B closed it with the button still held. Flight's
  layer stayed current and the game's in-game layer unbound until the release. After the release the game's layer was
  current and bound again, so the release never reached the game.
- **Combat:** on the flyer's turn with 11.1 ft of movement left, four D-pad up presses planned a climb to 7.0 m, shown
  refused with the reason. A refused it and spent nothing. One D-pad down recovered a climb to 6.0 m. Its cost line
  matched exactly the line derived from the game's own speed and turn ("Costs 9.8 ft of movement; 11.1 ft left this
  turn."), the measured climb was the planned one, and A spent exactly that.
- **Landing:** on the next turn, with flight mode reopened, Y landed the flyer for exactly the line shown ("Landing:
  Costs 19.7 ft of movement; 40 ft left this turn."), leaving 20.3 ft.
  B then closed flight mode, and the game's in-game layer had the input again.
- **No movement from presses:** no gamepad press dispatched a move order or moved the flyer.

| Screenshot | What it shows |
|---|---|
| `gamepad-02-flight-mode-open.png` | Flight mode open: the hint says "D-pad up/down: height   B: close". |
| `gamepad-03-took-off.png` | After A: flying at 3.0 m. |
| `gamepad-04-combat-start-window.png` | The console UI's "Get Ready for Battle" window, waiting for A. |
| `gamepad-05-climb-refused.png` | The refused climb, with the hint naming A, B and Y. The panel sits right of the console UI's portraits. |
| `gamepad-06-climb-recovered.png` | The affordable climb after D-pad down. |
| `gamepad-07-landed.png` | Landed; the panel shows the grounded flyer. |

## The game's gamepad layers (probe `20261208T044921Z`)
- **Mid-game switch:** switching to gamepad mode mid-game loads no gamepad layer. The layers come with an area load,
  so the scenario switches before the open-area transition.
- **In play:**
  - The base layer (`InGameBaseInputContext`) binds RT, LT and Options.
  - The in-game layer (`InGameMainInputContext`) is pushed above it and binds the other 17 actions, the right-stick
    click included.
  - No action is free. D-pad right is bound only on release.
- **Pushing Flight's layer:** the in-game layer is unbound while Flight's layer is on top, and the base layer stays
  bound. Popping restores the in-game layer.

## Not shown here
- **A real controller:** that physical presses reach Flight's poll, and that the game's own controls behave around
  flight mode. That means selecting the flyer, choosing a destination, the release after the hold, and the combat-start
  window. This is the owner playtest, `GAMEPAD-PLAYTEST.md`.
- **Game windows:** what happens when a game window opens while flight mode is open. Flight's layer is then no longer
  current and Flight reads no buttons. The playtest asks for this too.
