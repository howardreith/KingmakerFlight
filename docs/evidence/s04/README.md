# Sprint 04 evidence: the flight panel

Native run `20261208T183739Z-s04-ui-panel-open`:
- **Where:** the isolated copy, in the qualified open area.
- **Product:** head `07996cd`: the fixes for Pro's rereview of `4274303`, and the Codex rounds on them (round 3 found no
  blocking or medium issue). DLL SHA-256 `d78140a833bb7be314b4448dbf34833c8dc66765e7035bee8b9c2997986557c6`.
- **Verdict:** 18/18 checks, clean restoration.
- **Character:** the fixture's human ("Flight Tester"), given the vanilla Red Draconic Wings in the copy. The game names
  the toggle "Wings". For the held-press check the ally ("Baron") was given the same Wings, then had them removed.
- **Earlier passes:** `20261208T174041Z` (18/18, `518af33`) and `20261208T182632Z` (18/18, `6b61703`) showed the same
  held-press results before the Codex corrections. `20261208T045029Z` (16/16, `d1858c8`, after Codex round 14), `20261208T034411Z` (16/16,
  `436a1e4`) and `20261207T230731Z` (16/16, `353a0b8`) cover planning, cost, refusal, recovery, cancel and landing.
  They predate the held-press checks. The screenshots below are from the newest run.

| Screenshot | What it shows |
|---|---|
| `panel-01-panel-discovered.png` | The selected flyer with Wings on: the panel appears, says "Wings: can fly." and offers Take off. Before the Wings it was hidden. |
| `panel-04-climb-refused.png` | Turn-based, the flyer's turn, at 3.0 m with 11 ft of movement left: a planned climb to 7.0 m is shown refused in red with the reason. Confirm refused it and spent nothing. |
| `panel-05-climb-recovered.png` | After Lower: a climb to 6.0 m that "Costs 9.8 ft of movement; 11 ft left this turn". Confirm spent exactly that. |
| `panel-06-landing-shown.png` | The next turn, at 7.0 m after the held-press check's climb: "Landing: Costs 23 ft of movement; 36.7 ft left this turn." The readout above it still shows the held press's refusal: "Flight: the character's height changed while the button was held; nothing was done. Press it again." |
| `panel-07-landed.png` | Landed: 23 ft spent, 13.8 ft left. The panel shows the grounded flyer again. |

## A held click acts only on what its press began on (Pro S04-9-F1)
- **Fix:** a mouse press on a panel button records what the panel showed for that button: the character, its height,
  the plan, and the cost line the button acts on. The click that ends the press acts only if the panel still shows
  the same. Otherwise it is refused: "... while the button was held; nothing was done. Press it again." The
  execution-time checks (affordability, a stale plan) stay. Only the button's own click event consults the press; a
  direct invocation or a gamepad action acts on the panel as shown and leaves the press alone (Codex).
- **How it was exercised:** with the game's own UGUI event sequence sent to the Land button through the game's event
  system: pointer down, then the change, the panel's refresh (30 frames), then pointer up and the click. No mouse input
  was involved. Calling only the click handler could not reproduce the gap.
- **Selection change, out of combat:** Land was pressed on the flyer at 3 m. The airborne ally (also at 3 m) was then
  selected, and the panel showed "Flight: Baron" before the release. The click was refused as "the selection changed";
  both stayed at 3.0 m.
- **Height change, on the flyer's turn:** Land was pressed at 6.0 m. The flyer then climbed to 7.0 m by the ascend
  key's command, which cost 0.492 s of movement. The click was refused as "the character's height changed". The flyer
  stayed at 7.0 m, and exactly the climb was spent (0.492126 s against 0.492126 s); no landing was billed.
- **Positive control:** a fresh, unchanged press and release on Land, as the same UGUI events, landed the flyer and
  spent exactly the quoted 23 ft (3.445 s), once.
- **Takeoff read (Pro's rereview):** when a grounded character's height cannot be read, the takeoff now refuses with the
  same reason its quote shows. Before, the read threw and the native guard landed every flyer. This is covered offline
  only (`AnUnreadableHeightRefusesTheTakeoffWithoutFaultingTheOtherFlyer`: the other flyer stays airborne and nobody
  spends movement; it fails without the fix).

## Input
- **Kind:** of the 13 panel actions in the run, 12 reached their buttons through each button's own click handler, and
  the final Land through the UGUI event sequence above. Each click's record names its kind and why. The two held-press
  checks also used the UGUI event sequence.
- **Mouse path:** for 9 clicks the game window held the foreground, so the harness posted calibrated mouse moves to it.
  Unity's pointer stayed at the screen centre after every move, so it never reached a button and no press was posted.
  For the other 3 clicks the window lacked the foreground, so no mouse event was posted at all. Every such click fell
  back to the button's handler, and the record says so.
- **Click-through:** the check that no panel action issued a move order (counted at dispatch) covers the panel's own
  actions. It is not evidence that a real mouse click on the panel never reaches the world. That is the separate
  physical mouse check in `MOUSE-PLAYTEST.md`.

## Limits of the held-press evidence
- **Cost-only change:** natively, the held press was invalidated by a change of selection and by a change of height.
  A hold during which only the shown cost changes (the same character, height and plan) is covered offline only
  (`PanelViewTests.AConfirmHeldWhileThePlanOrItsCostChangesDoesNotAct`).
- **Synthetic interleavings (Codex, low):** a submit event sent between one frame's pointer-up and its click could
  still consume a held press, and so could a hook that re-enters a direct invocation. Neither comes from a player's
  mouse.
- **Real mouse:** none of this used a mouse the game follows; that is `MOUSE-PLAYTEST.md`.

## Observation
- **Movement bar fill:** in run `230731Z` the game's yellow movement line above the action bar matched the panel's
  "movement left": about a quarter at 11.4 ft, about half at 20.3 ft. This run's screenshots were not measured for it.
- **Movement bar number:** the bar's number ("29 / 40", "40 / 40") did not follow the movement left. Neither run
  establishes what it counts.

# Sprint 04 evidence: the flight panel on a gamepad

Native run `20261208T183940Z-s04-gamepad-open`:
- **Where:** the isolated copy, in the qualified open area, in the game's own gamepad mode.
- **Product:** head `bb203a9`: #9's corrections merged in, the fixes for Pro's rereview of `11a5c19`, and the Codex
  rounds on them (round 3 found no blocking or medium issue). DLL SHA-256
  `3b5786967673e6332c94dce2f1b3e67dc636c57a0c7a627e5e0f0084de2f63d4`.
- **Verdict:** 21/21 checks, clean restoration.
- **Same build, other runs:** `20261208T182825Z` (21/21, `c636ad7`) before Codex round 2's corrections.
  `20261208T180155Z` and `T180802Z` failed only the two new checks' setup: in the game's gamepad mode the harness
  could not select the ally alone (`SelectUnit` added it, and `UnselectUnit` left the flyer selected), so the panel stayed
  on the flyer. The checks were then rebuilt not to depend on selection.
- **Earlier passes (before the rereview):**
  - `20261208T061908Z` (18/18, `15d0f24`), after Codex gamepad round 6;
  - `20261208T053347Z` (18/18, `1573488`), after round 3;
  - `20261208T052415Z` (18/18, `972de1b`), after round 2;
  - `20261208T050942Z` (17/17, `751e981`), before round 2.
- **Preflight probe:** `20261208T044921Z` (see "The game's gamepad layers").

## Input, by kind
| Kind | In this run |
|---|---|
| Physical gamepad | **None.** DATA has no controller, and Rewired saw 0 joysticks. |
| Virtual gamepad | **None possible.** The game's Rewired data defines no custom controllers, and no OS-level virtual pad driver is installed. |
| Injected Rewired action reads | **All 20 flight press records**: the 18 before, plus the two new held sequences (panel loss; disable and unload), each counted as one. For each press the harness made the game's Rewired player report the button's action pressed for one frame (`Player.GetButtonDown`/`GetButton`), or held for 0.75 s for the open gesture. Flight's own poll read them. The game's own layers listen for Rewired input events and never saw these reads. |
| Game binding invoked by the harness | **1.** The console UI's "Get Ready for Battle" window (`CombatStartScreen`) holds turn-based combat until A is pressed. The harness called that window's own Confirm binding with an empty event. A player presses A there. |
| Direct API exercise | **0.** |
| Harness setup, not input | The harness selected the flyer (`SelectUnit`), walked it to use up its movement (`UnitMoveTo`), and spawned and started the encounter. For the new checks it turned the Wings off and on, took the flyer off again and set its height (`TryTakeOff`, `TrySetAltitude`), issued the two attack orders, and toggled and unloaded Flight through the loader's own callbacks. |

## What the run shows
- **Opening:** holding D-pad right opened flight mode. Flight's layer became current, and the game's in-game layer
  (`InGameMainInputContext`) was unbound while it was open, so the game's own D-pad and face-button actions stood
  aside.
- **Out of combat:** D-pad up planned a free takeoff to 3.0 m, and A took off. D-pad up then planned a climb, and B
  cancelled it with nothing changed. B with nothing planned closed flight mode. The game's in-game layer was then
  current and bound again, and Flight ignored D-pad up, Y and a short tap of D-pad right.
- **Closing while holding:** holding D-pad right reopened flight mode, and B closed it with the button still held. Flight's
  layer stayed current and the game's in-game layer unbound until the release. After the release the game's layer was
  current and bound again. That layer state is what was observed. Whether the release event itself reaches the game is
  not observable in this run: injected reads reach only Flight's poll, never the game's event-driven layers. It is left
  for the physical playtest.
- **Forced close while holding (Pro S04-10-F1):**
  - **Panel loss:** flight mode was opened by holding D-pad right. While it was held the flyer's Wings were turned
    off, so no selected character could fly and the panel went away. Sampled every frame: on the first frame the panel
    was hidden, the mode was already closed, and Flight's layer was current with the game's in-game layer unbound. It
    stayed so on every later held frame. After the release the game's layer was current and bound again, and Flight's
    layer was gone.
  - **Disable, then unload:** with flight mode opened by the hold, Flight was disabled through the loader. The mode
    closed at once, and Flight's layer stayed. The registered unload was then refused, with the layer still current.
    After the release the game's layer was current and bound, Flight's layer was gone (nothing then holds the
    unload), and Flight was enabled again.
  - **Not exercised natively:** the change-of-character branch (in gamepad mode the harness cannot change the selection
    alone), and the release event itself, which injected reads cannot show. Both are in the playtest.
- **Melee refusal in gamepad mode (Pro S04-10-F2):** out of combat, with the flyer at 5 m and the ally Baron selected,
  the ally (no Wings, so no panel of its own) was ordered to attack it. The order was refused for height, and the
  flight readout drew it: "Baron: attack refused, target is beyond vertical reach (height difference 5.03 m counts as
  2.51 m; reach 1.61 m)." It was not there before the order, and no keyboard hint was drawn. The same order carrying an
  AI attack action (`AttackAiAction`) was refused the same way and drew nothing. In gamepad mode the flyer stayed
  selected alongside the ally, so the panel showed the flyer, never the attacker.
- **Combat:** on the flyer's turn with 11 ft of movement left, four D-pad up presses planned a climb to 7.0 m, shown
  refused with the reason. A refused it and spent nothing. One D-pad down recovered a climb to 6.0 m. Its cost line
  matched exactly the line derived from the game's own speed and turn ("Costs 9.8 ft of movement; 11 ft left this turn."), the measured climb was the planned one, and A spent exactly that.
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
| `gamepad-08-melee-refusal-drawn.png` | Gamepad mode, out of combat: the refusal of the ally's melee order on the flyer at 5 m, drawn at the top left without key hints. The panel shows the flyer, with its gamepad hint. |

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
- **World destinations:** a destination the game rejects, followed by a valid move, chosen with the controller. The
  charter's full-flow claim rests on the playtest (step 7) for this; no harness run tests it.
- **Game windows:** what happens when a game window opens while flight mode is open. Flight's layer is then no longer
  current and Flight reads no buttons. The playtest asks for this too.
