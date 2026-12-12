# S07 owner check: the maneuverability pilot (physical mouse, keyboard and controller)

Native runs covered most of these flows with injected input: the gesture's own per-frame reads, the controls' own key
handler and the product's option entry, with the game's own d20 fixed by the harness where a case needed an outcome.
Not exercised natively: a climb confirmed from the panel or the controller (the native runs read the panel's notes and
confirm by key), killing the last enemy while hovering, and a saved "on" read at a fresh game start. No physical
mouse, keyboard or controller was used. Whether the pilot makes staying airborne a tactical decision, and reads clearly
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
4. (After the encounter, optional) Untick it with everyone on the ground. Restart the game: it loads unticked.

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
4. Point back the way A came and hold Ctrl: "180° reversal 10 ft … DC 20". Release, point about 30° off the last flight
   and hold Ctrl again: "30° bend 5 ft" with no check.
5. Point a few squares ahead and push the pointer up to climb as well. A rise up to 45° shows "climb … (half speed)"
   with no check. A steeper rise (a short route and a big climb) shows DC 20.
6. Click the ground normally (no Ctrl) while A is airborne: A stops at once, and the message says to fly with Ctrl and
   the mouse.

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
5. On a later turn (or with B), with the diagnostic panel on or the controller's flight mode, plan Higher. The pilot row shows "Climb: Fly DC 20
   (vertical), …%". Confirming rolls it, and the message shows the roll.
6. The pilot row also shows how far A has flown this turn against half a move, and what the end of the turn needs with
   its chance.

## 4. Staying aloft at the end of a turn

1. Fly more than half of A's move this turn and end the turn: no check, A stays up.
2. On a later turn, do not move A and end the turn. The panel had shown "hover check DC 15 at turn end", and the message
   shows the hover roll. On a success A stays up; on a failure A lands gently (no damage, no movement spent) and is told
   why.
3. On a later turn, fly a short way (one square) and end the turn: a slow-flight check, DC 10, the same way.
4. Kill the last enemy while A hovers in place: the encounter ends and no hover check is rolled.

## 5. Pilot off

With the pilot unticked (out of combat, everyone grounded), repeat 2.2, 3.1 and 4.2. There are no Fly checks, no turn
charges, a climb costs 1 m per metre at the first press, and nothing is rolled at the end of a turn, as in 0.1.2.

## Notes

- Everything here is provisional (Sprint 07 pilot). The fly speed, Average maneuverability, the 20° straight-travel
  limit and the stopped native move are adaptations recorded in `docs/MANEUVERABILITY.md`.
- Not part of the pilot: winged damage, collision, wind, falling, enemy flyers.
