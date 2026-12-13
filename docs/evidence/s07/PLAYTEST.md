# S07 owner check: the maneuverability pilot (physical mouse, keyboard and controller)

**Injected, not physical.** Native runs covered most of these flows with injected input: the gesture's own per-frame
reads, the controls' own key handler, the panel's own buttons, the controller's buttons through the game's own input
(VirtualPad), the game's move command run on the flyer, and the product's option entry, with the game's own d20 fixed by
the harness where a case needed an outcome (one roll left to the dice). No physical mouse, keyboard or controller was
used. Not exercised natively: killing the last enemy while hovering, a saved "on" read at a fresh game start, the
controller's own destination cursor (the native run issued the game's move command directly), Shift as the physical key
for the five-foot step (the run switched the turn's step mode), and a stationary attack. Whether the pilot makes staying airborne a tactical decision, and reads clearly
while doing so, is the owner's judgment.

This sheet is the physical check, on the candidate build named in the S07 handoff, with a **disposable profile and
save** (never the campaign; saving and loading in the air is still unsupported: land everyone before saving). Write
"pass", "fail: what happened" or "not observed" for each step.

**Setup.**
- A disposable save in a level outdoor area, with room to fly a few squares in each direction.
- Two party characters with Wings toggles (A and B): A in light or no armour, B in medium or heavy armour. Use A for the
  DC 20 steps: with a Fly modifier of -1 or less even a 20 cannot reach DC 20 (a natural 20 is not an automatic success
  on a skill check), and the label shows 0%.
- A turn-based encounter that can be started nearby (a few weak enemies).
- Note the stack (Flight alone, or with Call of the Wild and which version) and the area.

The dice are real here: a check can succeed or fail on any try. Where a step needs a particular outcome, repeat it on a
later turn or with the other character.

## 1. The switch (mod manager window, Ctrl+F10)

1. With everyone on the ground and no combat, open Flight's options. "Maneuverability pilot (experimental)" is unticked.
   Tick it; it stays ticked. Close and reopen the window: still ticked.
2. Take off with A, then try to untick it. It does not change, and the window says "Not changed: land everyone first…".
3. Land. Start the encounter. Try to change it: "Not changed: … only out of combat".
4. With it ticked and everyone on the ground, close the game and start it again: it is still ticked, and in the next
   encounter the readout shows the pilot's line (the saved "on" applied at load).
5. Untick it with everyone on the ground. Restart the game: it loads unticked.

## 2. Ordering flight in a turn-based encounter (pilot on)

On A's turn, airborne (take off with the Wings icon, then Page Up as needed):

Point first, then press Ctrl: Ctrl pins the point under the pointer. To compare another point, release Ctrl, move the
pointer, and press it again.

1. Point straight ahead a few squares away and hold Ctrl: the label shows the cost with no Fly check. Click: A flies there.
2. Point to A's side, at a right angle to the last flight, and hold Ctrl. The label shows "+ 90° sharp 5 ft" and
   "Fly check DC 15 (sharp turn 90°): Fly …, N% to succeed". Note the modifier: in heavy armour it should be well
   below A's Dexterity modifier.
3. Click. The message shows the roll ("Fly check: … Fly d20 … vs DC 15: success/failure").
   - On a success A flies there, the turn is charged the shown total, and the order's message follows the roll.
   - On a failure A does not move and nothing is charged. Point at another right angle and hold Ctrl: the label says
     "refused: a failed sharp turn cannot be tried again this turn".
4. On a fresh turn with no failed sharp turn (after a failed sharp turn the reversal is refused too: it turns through a
   sharp turn), with enough movement left, fly a short straight order first to set the heading. Point back the way A
   came and hold Ctrl: "180° reversal 10 ft … DC 20". Release, point about 30° off the last flight and hold Ctrl again:
   "30° bend 5 ft" with no check.
5. Point a few squares ahead and push the pointer up to climb as well. A rise up to 45° shows "climb … (half speed)"
   with no check. A steeper rise (a short route and a big climb) shows DC 20.
6. Click the ground normally (no Ctrl) while A is airborne, several times on a turn A has not moved. A does not move at
   all, the movement left does not change, the message says to fly with Ctrl and the mouse ("Nothing was moved or
   spent"), and the readout still says "Hover · DC 15".
7. With a known character, check exact numbers. Example: Fly +2 (Dex 15, no armour), speed 30 ft (half a move: 15 ft).
   - The readout at the start of A's turn: "Hover · DC 15 · 40% to stay up · failure lands here".
   - After a 5 ft move: "Slow flight · DC 10 · 65% …". After exactly 15 ft: still DC 10. After more than 15 ft:
     "Routine flight · no check at turn end".
   - A right angle: "Fly check DC 15 … Fly +2, 40% to succeed". A reversal: DC 20, 15%. A vertical climb: DC 20, 15%.
   - The Ctrl label's last line gives the turn end after the order ("after this order, turn end: …").
8. Force a failure (repeat until a turn roll fails), then, **keeping Ctrl down**, release the mouse and click again: no
   second roll, A does not move, no new aim appears, and the failure message stays.
9. Start an order, then Stop (S, or the game's Stop) before A reaches a turn on its route: only the distance walked (and a
   turn at the start, if the label showed one) is spent; the readout recomputes from the distance actually flown.
10. On a fresh turn, hold Shift for the game's five-foot step and step one square: the step is made, the readout moves to
    "Slow flight · DC 10", and a Ctrl order afterwards is refused ("after a five-foot step this turn …").
11. With A airborne and adjacent to an enemy, attack without moving: the attack happens, and the end-of-turn line is
    unchanged by it (no travel).
12. If an enemy frightens A (a fear effect), A's flight from it is the game's: it is not refused or stopped.
13. Hold Shift (step mode) and hold Ctrl over a destination: the label says the step mode is on and refuses the order.
14. After a five-foot step: Page Up, Page Down and a straight-up Ctrl aim are refused ("after a five-foot step …"); the
    Wings icon still lands. Also try releasing Shift while the step is still moving.
15. A +50° then −50° route (around a small obstacle): the label shows a 50° sharp turn (DC 15) for the first corner.
16. Press and hold the panel's Confirm while a Fly bonus changes (a buff ending), then release: refused, "check the panel
    again".
17. On a controller, press D-pad up and A together: the climb is only shown; press A again to roll it.
18. A route that turns right about 25° and, within 5 ft, left about 50° (a jog back across the course): the label shows
    a 50° sharp turn, DC 15, with one 5 ft fee. After a failed sharp turn this turn the same route is refused, also when
    the first 25° was flown by an earlier order.
19. On a controller, airborne at 3 m or higher: plan a descent (D-pad down), then press D-pad down and A together; on the
    ground, press D-pad up and A together: each time nothing changes and nothing is spent until a fresh A.

## 3. Climbs by key, panel and controller

Do this at 1.5 m or higher, so that Page Down can still descend afterwards (at 0.5 m, the lowest height, it cannot; land
with the Wings icon instead).

1. On A's turn, airborne, press Page Up once. Nothing changes, and the message previews the check: "climbing 1.0 m
   straight up needs a Fly check, DC 20 … Press again within 5 s to try".
2. Press Page Up again within 5 s. The roll is shown with the result. On a success A climbs 1 m and 2 m of movement is
   spent; on a failure A stays and nothing is spent.
3. After a failed climb, press Page Up again: refused, "a failed steep climb cannot be tried again this turn", with no
   preview and no roll. A climb planned on the panel is refused the same way for the rest of the turn.
4. Page Down at any time: A descends 1 m for 1 m, with no check.
5. On a later turn (or with B), with the diagnostic panel on or the controller's flight mode, plan Higher, and end the
   turn without confirming: on the next turn the plan is gone. Plan Higher again on that turn: the pilot row shows
   "Climb: Fly DC 20 (vertical), …%". Confirming rolls it, and the message shows the roll once, with either result (a
   success climbs; a failure stays and spends nothing).
6. The pilot row also shows how far A has flown this turn against half a move, and what the end of the turn needs with
   its chance.

7. On a controller (the game's gamepad mode), with A airborne: the readout line is there with flight mode closed; open
   flight mode, plan a climb (D-pad up), wait until the plan shows, confirm (A): the game's natural roll is shown once,
   with either result (a success climbs; a failure stays and spends nothing). After a failed climb, cancel the climb
   plan that remains (B), since a refused climb stays planned. Then, at 1.5 m or higher with enough movement left, press
   D-pad down and A together: the panel previews a lower height and nothing changes or is spent; a fresh A descends
   once. Then try to move A with the game's
   own destination cursor: A does not move, and the message says the controller can change height and land while
   horizontal flight is ordered with the mouse. Switching to the mouse does not give a failed maneuver a new roll.

## 4. Staying aloft at the end of a turn

1. Fly more than half of A's move this turn and end the turn: no check, A stays up.
2. On a later turn, do not move A and end the turn. The panel had shown "hover check DC 15 at turn end", and the message
   shows the hover roll. On a success A stays up; on a failure A lands gently (no damage, no movement spent) and is told
   why.
3. On a later turn, fly a short way (one square) and end the turn: a slow-flight check, DC 10, the same way.
4. Kill the last enemy while A hovers in place: the encounter ends and no hover check is rolled.
5. Hold Ctrl over a destination as A's turn ends with no travel, and let the hover check fail (repeat on later turns):
   A lands, and the roll stays readable above any "order cancelled" line.

## 5. Pilot off

With the pilot unticked (out of combat, everyone grounded), repeat 2.2, 3.1 and 4.2. There are no Fly checks, no turn
charges, a climb costs 1 m per metre at the first press, and nothing is rolled at the end of a turn, as in 0.1.2.

## Notes

- Everything here is provisional (Sprint 07 pilot). The fly speed, Average maneuverability, the 20° straight-travel
  limit and the stopped native move are adaptations recorded in `docs/MANEUVERABILITY.md`.
- Not part of the pilot: winged damage, collision, wind, falling, enemy flyers.
