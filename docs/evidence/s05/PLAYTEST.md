# S05 owner check: Wings, landing and mouse elevation (physical mouse and controller)

Native runs covered these flows with injected input (UGUI events on the real slot button, and the gesture's own per-frame
reads); no physical mouse, keyboard or controller was used. This sheet is the physical check, on the candidate build named
in the S05 handoff, with a **disposable profile** (never the campaign). Write "pass", "fail: what happened", or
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
   spent equals the label's cost.

## 3. Cancel, refuse, recover, ordinary input

1. Make a plan, then release Shift before clicking: nothing moves or spends. Make another and press Esc: same.
2. Point at a place A cannot reach (a closed area, behind a wall): the label is red ("no route to that point"); click:
   refused; then make a valid plan and fly.
3. Without Shift: an ordinary click moves A on the ground route at its height; a UI click works; drag the camera with
   the middle mouse button; move the camera to the screen edge; select characters. With Shift held and **no** flying
   character selected, the game's own Shift behaviour is unchanged.
4. While holding Shift over the action bar or a panel, then moving onto the floor: no plan starts until Shift is pressed
   again over the floor.

## 4. Physical input regression (from Sprint 04)

Use the existing mouse sheet (`docs/evidence/s04/MOUSE-PLAYTEST.md`) and controller sheet
(`docs/evidence/s04/GAMEPAD-PLAYTEST.md`), unchanged except that the Wings icon now also takes off and lands. With the
camera fixed, prove the ground under each tested UI point is walkable and return to the start before the real UI click.
Controller: flyer selection and destination with the controller alone, a forced close while D-pad right is held, its
physical release, the battle confirmation dialog and the menu. For an A→B switch while held, observe the still-visible
panel change names; if the game closes flight mode first, write "character switch unobserved".

Keep each result open ("not observed") until it has been seen on the device.
