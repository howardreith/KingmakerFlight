# Sprint 04: the physical gamepad playtest

DATA has no gamepad: no XInput device in slots 0–3, no game-controller HID device, and no virtual-pad bus driver. So
no physical controller press has reached the game in any Sprint 04 run. The native scenario delivers every flight
press as an injected Rewired action read (see `README.md`, "Gamepad input"). That proves Flight's gamepad mode, but not
that a real controller reaches it, or that the game's own selection and movement work around it. This one playtest
closes that gap. It takes about fifteen minutes.

## Setup
- **Build:** PR #10's tested DLL (its SHA-256 is in the PR body), installed the way you normally install Flight.
- **Controller:** an Xbox or PlayStation controller, connected before the game starts.
- **Game:** the controller setting is on Gamepad, and the console-style UI shows.
- **Party:** one character with an activatable Wings ability (the Red Draconic Wings is the qualified one), outdoors,
  out of combat, with turn-based combat enabled in the options.
- **Hands:** keyboard and mouse untouched from here on. If you need either, the test stops there; write down where.

## Steps
Write down what the panel's last line says at each step, and anything unexpected.

1. **Select** the Wings character with the game's own controller controls, and toggle Wings on. The flight panel
   (upper left) shows the character, "Wings: can fly." and the hint "Hold D-pad right: flight controls".
2. **Tap first:** tap D-pad right briefly. Whatever the game does with that tap happens, and flight mode does not open.
3. **Open:** hold D-pad right for about half a second. The hint changes to "D-pad up/down: height   B: close". When
   you let go, the game's own D-pad right action must not happen. While flight mode is open, the game's own D-pad and
   face-button actions do nothing.
4. **Take off:** press D-pad up. The panel shows "Take off to 3.0 m?" and "Free out of combat." Press A (Cross). The
   character rises to 3 m, and the panel says "Flying at 3.0 m".
5. **Cancel:** press D-pad up again, so the panel plans a climb. Press B (Circle). The plan disappears, the height
   stays 3 m, and flight mode stays open.
6. **Destination:** press B with nothing planned. Flight mode closes and the hint returns to "Hold D-pad right: flight
   controls". Now move the character with the game's own controller controls to a spot about 10 m away. It travels at
   3 m, with the game's own path preview and movement.
7. **Refusal:** start a fight near an enemy, using controller controls only. The game first shows "Get Ready for
   Battle": press A there. On the character's turn, walk until about a quarter of the movement bar is left. Hold
   D-pad right, then press D-pad up until the panel shows the plan in red: "Refused: not enough movement left". Press
   A. Nothing happens, and no movement is spent.
8. **Recover:** press D-pad down until the cost line is no longer red ("Costs … of movement; … left this turn"). Press A.
   The character climbs, and the movement bar drops by the cost shown.
9. **Land:** on the character's next turn, with flight mode open, the panel shows "Landing: Costs … of movement". Press
   Y (Triangle). The character lands, and the movement bar drops by that cost.
10. **Resume:** press B to close flight mode. Move the character and end the turn with the controller. Everything
    behaves as it does without Flight.

## What to report
For each step: pass or fail, the panel's last line, and a screenshot where something differs. Also report:
- the controller model;
- whether any button did two things at once (both Flight's action and the game's own action);
- whether a game window (inventory, map, menu) opened during flight mode, and what the buttons did then.
