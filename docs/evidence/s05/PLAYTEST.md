# S05 owner check: Wings, landing and mouse elevation (physical mouse and controller)

Native runs covered these flows with injected input (UGUI events on the real slot button, and the gesture's own per-frame
reads); no physical mouse, keyboard or controller was used. This sheet is the physical check, on the candidate build named
in the S05 handoff (`KingmakerFlight-0.1.0-alpha.2-candidate.5.zip`, DLL `1b066e51…`), with a **disposable profile**
(never the campaign). Write "pass", "fail: what happened", or
"not observed" for each step.

**Setup.** A disposable save in a level, walkable area, with two party characters that each have Wings (A and B) and one
without. Land everyone before saving. Note the stack (Flight alone, or with Call of the Wild and which version) and the
area. If you use Tenebrous Depths, note the floor and scene.

## 1. Wings and landing

1. Select A on the ground with its Wings on. The Wings icon is **unlit**. Hover it: "Flight: Click to take off to 3.0 m.
   Free out of combat." appears beside the game's own Wings tooltip.
2. Click the icon once. A rises to 3 m and the icon **lights**. Hover: "Click to land from 3.0 m."
3. Click again. A lands; the icon is unlit; A's wings are still visible (the Wings stay on).
4. Turn A's Wings off (the game's own way, if available), then click the icon once: the Wings come on and A takes off.
   Double-click quickly: A takes off once and does not land again at once.
5. Repeat 2 and 3 with B.
6. Press on A's Wings icon, keep the button down, select B (keyboard or portrait), release: nothing happens, and the
   message says the selection changed.

   Held press that showed a refusal: in a real-time fight (turn-based mode off), with A on the ground, press on the
   icon and keep the button down (the hint says flight orders are not available in real-time combat). Keep holding
   until the fight ends, then release: A does not take off.

   Held press, same character:
   - A on the ground: press on the icon and keep the button down, press **Page Up** (A takes off), release. A stays in
     the air, and the message says what the button would do changed while it was held.
   - A flying at 3 m: press and hold, press Page Up (A climbs to 4 m), release. A stays at 4 m, same message.
   - Click the icon again normally: A lands.
7. In a turn-based encounter on A's turn, take off from the icon (hover first: the cost is shown). Walk until less than
   10 ft of movement is left, then hover and click the icon to land: refused with "not enough movement left", the icon
   stays lit, A stays up and the movement is unchanged. On A's next turn, land from the icon: it spends the shown cost.

## 2. Choosing a point and a height

With A flying:
1. Point at a floor landmark and hold **Shift**. A green route, a ring on the landmark, a vertical line and a label
   appear. Move the mouse up: the label's height rises in whole metres, the ring stays on the landmark. Click while still
   holding Shift: A climbs first, then flies along the shown route to the landmark, at the shown height.
2. Repeat for a descent (move the mouse down): A flies to the point, then descends.
3. Point at the spot under A itself, hold Shift and move up: only the height changes.
4. In a turn-based encounter on A's turn: plan a long move with a big climb until the label turns **red** ("not enough
   movement left"); click: refused, nothing moves. Lower the plan until it is green and click: A arrives and the movement
   spent is the label's cost or a little under it (never over).
5. **Screen edges.** Pin a point with the pointer near the top of the screen, move the pointer up to the edge and keep
   pushing: the height keeps rising to 9 m, the ring stays on the point, and the label stays readable. Note whether the
   camera scrolls while you push, and whether that gets in the way. Repeat near the bottom edge, down to 0.5 m.
6. **Around an obstacle.** Pin a point behind a rock, tree or wall so the green route bends. Out of combat, and again in
   a turn-based encounter: A follows the shown route around it, corner by corner, and the label's cost holds. Note any
   pause at the corners, and whether the route lines are hidden by foliage.
7. **Stop and newer orders.** For each of these, nothing more of the flight order should happen afterwards:
   - order a climb with a move, and press the game's **Stop** at once, before A starts moving: A stays put at the new
     height;
   - order a climb with a move, and at once right-click or click an ordinary ground move elsewhere: A goes there
     instead;
   - order a move with a descent, and press Stop just as A reaches the point: A does not descend;
   - the same three with **Hold**;
   - order a move with a descent, and press **Page Up** while A is on its way: A arrives and stays at the height Page
     Up gave it, with no descent and nothing more spent.
8. **One order at a time.** While A is still flying an order, hold Shift on another point: the label is red ("the
   previous flight order is still being carried out") until A arrives, then turns green.

**If a reachable point shows "no route".** This was seen once in a native run, in turn-based combat, straight after the
movement left changed; the next preview found the route. If it happens, note:
- where (the area and roughly the spot);
- the combat state (out of combat, turn-based, whose turn);
- whether the character or the camera had just moved;
- whether aiming again clears it at once.

## 3. Cancel, refuse, recover, ordinary input

1. Make a plan, then release Shift before clicking: nothing moves or spends. Make another and press Esc: same.
2. Point at a place A cannot reach (a closed area, behind a wall): the label is red ("no route to that point"); click:
   refused; then make a valid plan and fly.
3. Without Shift: an ordinary click moves A on the ground route at its height; a UI click works; drag the camera with
   the middle mouse button; move the camera to the screen edge; select characters. With Shift held and **no** flying
   character selected, the game's own Shift behaviour is unchanged.
4. While holding Shift over the action bar or a panel, then moving onto the floor: no plan starts until Shift is pressed
   again over the floor.
5. **Windows and dialogue.** With a preview showing, open the inventory (keep Shift down): the preview disappears, and
   it does not come back when the window closes until Shift is pressed again. Click to fly and open the inventory in the
   same instant: A does not fly afterwards. With Shift held, start a dialogue or open the menu: no preview there.
6. **A window during the flight.** Order a long move with a descent and open the inventory while A is on its way. Close
   it: A stands where it stopped, does not go on, and does not descend.
7. **Leaving the area and forced landings.** Order a long move with a descent and leave the area while A is on its way
   (an area exit, or the map): in the next area A stands still on the ground and nothing more happens. In a real-time
   fight (turn-based mode off), order a long move and let an enemy start the fight on the way: A lands and the rest of
   the order does not happen.

## 4. Physical input regression (from Sprint 04)

Use the existing mouse sheet (`docs/evidence/s04/MOUSE-PLAYTEST.md`) and controller sheet
(`docs/evidence/s04/GAMEPAD-PLAYTEST.md`), unchanged except that the Wings icon now also takes off and lands. With the
camera fixed, prove the ground under each tested UI point is walkable and return to the start before the real UI click.
Controller: flyer selection and destination with the controller alone, a forced close while D-pad right is held, its
physical release, the battle confirmation dialog and the menu. For an A→B switch while held, observe the still-visible
panel change names; if the game closes flight mode first, write "character switch unobserved".

Keep each result open ("not observed") until it has been seen on the device.
