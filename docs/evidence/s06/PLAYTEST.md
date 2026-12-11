# S06 owner check: hover stance, 0.5 m takeoff, aerial aiming, no panel (physical mouse, keyboard and controller)

Native runs covered these flows with injected input (UGUI events on the real slot button, the gesture's own per-frame
reads, the controls' own key command); no physical mouse, keyboard or controller was used, and how the stance and the
markers read to the eye is the owner's judgment. This sheet is the physical check, on the candidate build named in the
S06 handoff and the release notes (the release build; DLL `73a07e90…`; it replaces candidate 4 after the owner's
fourth review), with a **disposable profile and save** (never the campaign;
saving and loading in the air is still unsupported: land everyone before saving). Write "pass", "fail: what happened", or
"not observed" for each step.

**Setup.** A disposable save in a level, walkable outdoor area with a rock, wall or gap to fly around, and an area exit
nearby. Two party characters with Wings (A and B) and one without; if you can, make one of them a woman and put one in
a robe. Note the stack (Flight alone, or with Call of the Wild and which version) and the area.

## 1. Takeoff and landing by the Wings icon

1. Select A on the ground with its Wings on. Hover the Wings icon: "Flight: Click to take off to 0.5 m. Free out of
   combat."
2. Click the icon once. A rises just clear of the ground (0.5 m), not to a cruising height, and the icon lights.
3. Hover again: "Click to land from 0.5 m." Click: A lands, the icon is unlit, the Wings stay on.
4. Turn A's Wings off, then click the icon once: the Wings come on and A takes off to 0.5 m. A quick double click takes
   off once and does not land again.
5. In a turn-based encounter on A's turn, on the ground: the hint shows the takeoff costing 1.6 ft of movement; the
   click spends that.
6. The refusal needs A **on the ground with under 1.6 ft left**, and a landing costs 1.6 ft itself, so do it on a turn
   that A starts on the ground (land at the end of the turn before, or begin the fight grounded): walk until under
   1.6 ft of movement is left, then click the icon. Refused, "not enough movement left"; A stays on the ground and
   nothing is spent.

## 2. The stance (your eye is the test)

Look at A from the side and from the front, zoomed in. In each case the torso should look as it does on the ground, the
legs should hang beneath the hips with the knees only slightly relaxed and the feet below the knees, toes a little
down. It must not read as sitting, squatting, kneeling or riding.

1. Hovering at 0.5 m, idle.
2. Climb to 3.5 m (Page Up three times from 0.5 m: 1.5, 2.5, 3.5; or Ctrl and the mouse), idle.
3. Travelling at each height: the legs sweep a little back and do not walk or run.
4. A melee attack and a ranged attack or spell at 0.5 m and at 3.5 m. At 0.5 m the lunge may draw the legs up to keep the
   feet off the ground: note whether that still reads as a flyer and not as a seat.
5. Landing: the ordinary stance returns at once, with no leftover leg angle.
6. The same on B, and on the woman and the robe if you have them. Note anything odd with a shield, a two-handed weapon
   or a long robe.
7. Take off while A is walking or running: note whether the feet hang at an odd angle for that flight.

## 3. Aiming out of combat

With A flying:
0. The aim key is **Ctrl** (it was Shift until the review; Shift is the game's five-foot step). Check that Shift does
   nothing of Flight's any more: in a turn-based fight, the game's five-foot step on Shift works with a flyer selected.
1. Hold **Ctrl** over a floor point. You should see only: a faint ring on the ground at the point, a thin vertical line,
   the marker in the air at the height shown, and the label beside the marker. **No line from A** across the ground or
   through the air. Move the mouse up and down: the marker and the label follow in whole metres, the ground ring stays.
2. Click while holding Ctrl. The marker stays in the air (paler) until A has arrived and finished its height change,
   then disappears.
3. **Screen edges, with the game's screen-edge scrolling on** (its default; Options, Controls). Pin a point near the
   top of the screen and push the pointer against the edge: the height keeps rising to 9 m, the label stays readable,
   and **the camera does not scroll** while Ctrl is held. Repeat near the bottom edge, down to 0.5 m, and once with the
   pointer in a corner. Release Ctrl with the pointer still at the edge: the camera scrolls again as it always did.
   Note whether the marker or the vertical line is hard to see against the scenery or hidden by foliage. (No run has
   had a real pointer at the screen's edge: the runs replace the camera's own reading of it.)
4. **Around an obstacle.** Pin a point behind a rock, wall or gap. No route is drawn, yet after the click A flies around
   the obstacle to the point. Note whether the missing route ever surprised you.
5. **Invalid destination.** Pin a point A cannot reach: the ring, the line, the marker and the label turn red ("no route
   to that point"), still with no route line. Click: refused, nothing moves, no marker stays.
6. **Cancel.** Make a plan and release Ctrl: everything disappears, nothing moves. Again with Esc.
7. **Stop.** Order a height change alone (point at A's own spot) and press the game's Stop at once: the marker goes at
   once, the height stands. Order a move and press Stop on the way: A stops and the marker goes.
8. In a turn-based encounter on A's turn: the green route **is** drawn, with the cost in the label; the click spends
   the cost shown or a little less.
9. In a turn-based encounter, order a move around an obstacle with a height change, and keep moving the mouse over the
   ground while A flies: A finishes the whole order. It does not stop between the pieces of its route, and the height
   change on arrival is made. (The game's own click prediction used to end such an order.)
10. In a turn-based encounter with exactly, or barely more than, the movement the label asks for: the order is carried
    out in full, or refused at the click, and it spends no more than the label's cost. The guide's two exceptions
    remain: if something else spends A's movement on the way, or A's speed changes on the way (Grease, a slowing
    effect), the height change on arrival is decided afresh and can be refused after the move. Your own Stop or a new
    order ends the order where it is. A height key does not stop the move: A flies on to the point, and only the
    height change that was to follow on arrival is dropped (step 15).
11. With A flying and selected, hold Ctrl and click on another character: that is Flight's aim now, not the game's
    "walk to the ground under this character". Land A, and the game's Ctrl click works as it always did.
12. **The hints.** With A flying and selected, its line in the readout at the upper left ends "… End land, Ctrl + mouse
    to aim)". While you hold Ctrl two more lines appear there (how to set the height; "Click to fly · Release Ctrl or
    press Esc to cancel"). Nothing of Flight's is drawn over the game's bars, in or out of a turn-based fight. If you
    play at another resolution or with a scaled interface, check it there as well.
13. **The next click is the game's.** In a turn-based encounter on A's turn: Ctrl-click a flight order to a point some
    way off, let go of Ctrl and the button, and at once click somewhere else without Ctrl (an ordinary move), or
    Shift-click a five-foot step. The game's click must never be swallowed. If it comes before A has set off, A does
    what the game's click says and Flight reports "flight order cancelled: the character was given another order"; if A
    was already on its way, the game's order replaces the rest of the flight order.
14. **A height key against a click.** Ctrl-click a level move (no height change) and press Page Up as fast as you can
    after the click. Either A climbs and does not move, or, if the move had already started, A moves and climbs. It
    must never move and then come back down to the old height. When the click was cancelled, the display still shows
    the Page Up's own message (the height and what it spent), with "Pending flight order cancelled." under it.
    Repeat with too little movement left for the climb: the display shows the refusal ("not enough movement left")
    with the same line under it, and nothing claims the height changed.
15. **A height key on the way.** In a turn-based encounter order a move that climbs on arrival; while A flies, press
    Page Up and then Page Down. The marker goes at the first key and A keeps flying to the point. On arrival A stays
    at the height your keys left it: the line "a height command was given since the order; the climb was not made" is
    added under the last key's own message, and the turn is charged the walk and your two key presses, not a third
    metre.
16. **A second click with Ctrl still down.** Aim a height change above A's own spot, click, and with Ctrl still held
    click again somewhere else (and once as a real double click). Nothing more happens: no ground move, no new aim.
    Do the same with a travelling order: click to fly, keep Ctrl down, and click elsewhere while A is on its way; A
    finishes the first order. Let go of Ctrl: an ordinary click is the game's again at once, and pressing Ctrl again
    starts a new aim.
17. **A game click against a waiting flight order.** As step 13, and watch where A ends up: it must reach the point of
    your ordinary click (or make its five-foot step), not stop short or stand still.
18. **Ability targeting after a flight order, Ctrl still down.** Ctrl-click a flight order, keep Ctrl held, and pick a
    targeted spell or ability (from the action bar, or its hotkey). The game's targeting must work as always: the
    target click is the game's and casts on what you click; Flight does not take it. Do it once while the order is
    still travelling and once after it has finished.
19. **A refused click and a new press of Ctrl.** In a turn-based encounter, Ctrl-click a flight order with exactly
    the movement the label asks for, let go of Ctrl at once, press it again over the action bar, then move the
    pointer back over the ground. If the order is refused (for example a cost that rose), no preview must come back,
    and a click with that Ctrl still down must do nothing of Flight's.

## 4. No panel with mouse and keyboard

1. In all of the above (on the ground with Wings, hovering, aiming, moving, landed) there is no Flight panel at the left
   of the screen. The one-line readout at the upper left ("A flying at 0.5 m …") and Flight's short messages are still
   there.
2. Open the mod manager (Ctrl+F10), find Kingmaker Flight, tick the diagnostic panel option: the panel appears for the
   selected Wings character and nothing about the flight changes. Plan a height on it, then untick the option: the
   panel disappears and nothing happened. Close the mod manager, restart the game: the option is as you left it.
   Leave it off.
3. A character whose Wings have no icon (mutagen wings, if you have one): **Page Up** takes it off, Ctrl and the mouse
   fly it, **End** lands it.

## 5. Keys

1. On the ground: **Page Up** takes A off to 0.5 m. **Page Up** again: 1.5 m. **Page Down**: 0.5 m. **Page Down** again:
   refused (already at the minimum; land instead). **End**: A lands.
2. In a turn-based encounter on A's turn: each key's message says what it spent and what is left ("flying at 0.5 m
   (1.6 ft of movement spent; … left this turn)"). Take off, climb once, and land: the three "spent" figures are 1.6 ft,
   3.3 ft and 4.9 ft, and each "left" figure is the previous one less what was spent.
3. If you can cast Grease: with A at 1.5 m on its turn, put Grease under it and press **End**. Whether or not A falls,
   the message says 4.9 ft spent.

## 6. Controller

Use the Sprint 04 controller sheet (`docs/evidence/s04/GAMEPAD-PLAYTEST.md`) with these differences. Where the two
disagree, this sheet is the one to follow. In particular the Sprint 04 step "Switch character while holding" expects
the panel to stay visible and follow the new character: **that is no longer so**. Selecting another character closes
flight mode and the panel disappears (step 6 below); only the one line names the new character.

1. **Flight mode closed.** In the game's gamepad mode, select A (Wings on, on the ground): there is **no Flight panel**.
   One line near the upper left, to the right of the party portraits and not over them, reads "A: Hold D-pad right
   for Flight". Select only a character without Wings: no line.
2. **Open.** Hold D-pad right for half a second: the Flight panel appears for A with its buttons, and its last line
   names the controller's buttons; the one line at the upper left is gone. A short tap of D-pad right does nothing for
   Flight.
3. **Fly.** D-pad up plans the takeoff to **0.5 m**, and pressing it again on the ground does not raise that plan;
   confirm. After the takeoff, D-pad up plans 1.5 m, 2.5 m and so on.
4. **Close.** With nothing planned, press B (Circle): the panel disappears at once, the line reads "A flying at … m
   (Hold D-pad right for Flight)", and the D-pad is the game's again.
5. **Close while holding.** Hold D-pad right until the panel opens, keep holding, and press B: the panel disappears at
   once; when you let go of D-pad right, the game does not act on that release (no formation change, no menu).
6. **Closed by the game.** Open flight mode, plan a height (D-pad up), then open the inventory: no Flight panel over or
   after the inventory; back in play the line is there, and opening flight mode again shows nothing planned. Do the
   same and, instead of the inventory, select another character: the panel disappears, or shows nothing planned if the
   new character can fly and you open flight mode for it.
7. **Wings without an icon** (if you have such a character): the line names it, and flight mode takes it off, changes
   its height and lands it.

## 7. Leaving the area and forced landings

1. Order a long move with a descent and leave the area while A is on its way (an area exit, or the map): in the next
   area A stands on the ground, nothing more happens, and no marker or ring from the old area is left on screen.
2. With turn-based mode off, order a long move and let an enemy start a fight on the way: A lands, the rest of the order
   does not happen, and the marker goes.

Keep each result open ("not observed") until it has been seen on the device.
