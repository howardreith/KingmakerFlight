# Sprint 04: the physical gamepad playtest

DATA has no gamepad: no XInput device in slots 0–3, no game-controller HID device, and no virtual-pad bus driver. So
no physical controller press has reached the game in any Sprint 04 run. The native scenario delivers every flight
press as an injected Rewired action read (see `README.md`, "Gamepad input"). That proves Flight's gamepad mode, but not
that a real controller reaches it, or that the game's own selection and movement work around it. This one playtest
closes that gap. It takes about twenty minutes.

## Setup
- **Profile:** a disposable profile and save, never a campaign you want to keep. This build can reload a character
  saved while airborne at a height Flight can no longer clear.
- **Build:** PR #10's tested DLL (its SHA-256 is in its newest receipt comment), installed the way you normally install
  Flight. It carries #9's panel, so the separate mouse check (`MOUSE-PLAYTEST.md`) uses the same build.
- **Controller:** an Xbox or PlayStation controller, connected before the game starts.
- **Game:** the controller setting is on Gamepad, and the console-style UI shows.
- **Party:** two characters with an activatable Wings ability (the Red Draconic Wings is the qualified one); call them
  A, the one the steps fly, and B. Outdoors, out of combat, with turn-based combat enabled in the options.
- **Hands:** keyboard and mouse untouched from here on. If you need either, the test stops there; write down where.

## Steps
Write down what the panel's last line says at each step, and anything unexpected.

1. **Select** the Wings character with the game's own controller controls, and toggle Wings on. The flight panel
   (upper left, right of the portraits) shows the character, "Wings: can fly." and the hint "Hold D-pad right: flight
   controls".
2. **Tap first:** tap D-pad right briefly, and write down what the game does on screen. Flight mode must not open. If
   the tap does nothing visible, write "not observable": the release checks below then can't be judged by eye, and
   each of them is recorded as "not observable" too.
3. **Open:** hold D-pad right for about half a second. The hint changes to "D-pad up/down: height   B: close". Let go:
   whatever the tap did in step 2 must not happen now.
4. **Take off:** press D-pad up. The panel shows "Take off to 3.0 m?" and "Free out of combat." Press A (Cross). The
   character rises to 3 m, and the panel says "Flying at 3.0 m".
5. **Cancel:** press D-pad up again, so the panel plans "Climb to 4.0 m?". Press B (Circle). The plan disappears, the
   height stays 3 m, and flight mode stays open.
6. **Game menu:** press D-pad up to plan a climb again, then open the game's menu with its Menu (Options) button.
   - **While the menu is open:** the D-pad and A act on the menu, not on the plan.
   - **Close the menu** with the game's controls. The height is still 3 m. Then either the plan and flight mode are as
     they were, or the panel hid while the menu was open and has come back with flight mode closed and no plan.
   - **Write down which happened.** If flight mode is still open, press B to cancel the plan.
7. **Close while holding, then move:**
   - **Close with the button held:** with nothing planned, hold D-pad right. If flight mode was closed after step 6,
     this opens it; if it was open, nothing changes. Keep holding and press B: flight mode closes, and the hint returns
     to "Hold D-pad right: flight controls".
   - **Let go of D-pad right:** whatever the tap did in step 2 must not happen now.
   - **Tap again:** tap D-pad right briefly once more. The step 2 action happens again, showing normal input is back.
   - **Switch character while holding:** turn B's Wings on too, then select A alone again. Hold D-pad right until flight
     mode opens on A. Keep holding, and select B alone with the game's controls. The panel must stay visible, its title
     must change from A's name to B's, and flight mode must close (the hint returns to "Hold D-pad right: flight
     controls"); nothing Flight does acts on B. Let go of D-pad right: whatever the tap did in step 2 must not happen now
     (or "not observable"). If the game's own selection controls close flight mode before the panel's name changes, or
     cannot be used while D-pad right is held, write "character switch unobserved" and what happened. A character
     without Wings would only hide the panel, which the native run already covers, so use B. Then turn B's Wings off
     and select A alone again.
   - **Rejected destination:** with the game's own controls, point at a spot the game refuses as a destination (inside
     a rock or building, or across a cliff the cursor marks as unreachable) and confirm it. The game refuses it, and
     the character does not move. Write down what the game showed.
   - **Move:** then move the character with the game's own controls to a valid spot about 10 m away. It travels at 3 m,
     with the game's own path preview and movement.
8. **Combat:** start a fight near an enemy, using controller controls only. The game first shows "Get Ready for
   Battle": press A there. On the character's turn, walk until about a quarter of the movement bar is left.
9. **Refusal:** hold D-pad right to open flight mode, then press D-pad up until the panel shows the plan in red:
   "Refused: not enough movement left". Note the panel's "Movement left" figure. Press A. Nothing happens, and that
   figure doesn't change.
10. **Recover:** press D-pad down until the cost line is no longer red ("Costs X ft of movement; Y ft left this
    turn"). Note X and Y. Press A. The character climbs, and "Movement left" drops from Y to about Y − X.
11. **End the turn:** press B to close flight mode, then end the turn with the game's own controls. When the
    character's next turn comes, select it with the game's controls if it isn't selected.
12. **Land:** hold D-pad right to open flight mode. The panel shows "Landing: Costs X ft of movement; Y ft left this
    turn". Press Y (Triangle). The character lands, and "Movement left" drops from Y to about Y − X.
13. **Resume:** press B to close flight mode. Move the character and end the turn with the controller. Everything
    behaves as it does without Flight.

## What to report
For each step: pass or fail, the panel's last line, and a screenshot where something differs. Also report:
- the controller model;
- whether any button did two things at once (both Flight's action and the game's own action);
- whether a game window (inventory, map, menu) opened during flight mode, and what the buttons did then.
