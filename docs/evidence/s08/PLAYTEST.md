# S08 owner check: a steady target and one continuous flight (physical mouse, keyboard and controller)

**Injected, not physical.** The native runs drove the aim with injected gesture reads (Ctrl, the pointer's height, the
pinned point) and issued the game's own moves; no physical mouse, keyboard or controller was used. One case also posted
mouse-move messages to the game window, but they did not move the game's own pointer: 0 px vertically on DATA and on
DESKTOP (the only axis recorded in those runs), and 0 px on both axes in the DESKTOP runs that record both. The game's own
pointer and cursor path was therefore **not** exercised natively; step 1 is the first test of it. Every step below is **not observed** until you
mark it. Use the candidate build named in the S08 handoff with a **disposable profile and save** (land everyone before
saving). Write "pass", "fail: what happened" or "not observed" for each step.

**Setup.** A disposable save in a level outdoor area with room for 8 m of flight in some direction; a party character
with a Wings toggle (A); a turn-based encounter that can be started nearby. The maneuverability pilot is **off** for
sections 1 and 2 (the default).

## 1. Your two exploration reports (pilot off, out of combat)

1. Take off with the Wings icon. Point at reachable ground a few squares away, hold Ctrl and move the mouse slowly up and
   down, through A's current height and back, then quickly. The aerial marker and its label stay **green** the whole
   time (for a moment just after Ctrl goes down they may show a pale "finding the route..." cue, never red). Also with
   the pointer pushed against the screen's top and bottom edges, and while the camera moves.
2. With the target a few metres above A, click once. A travels toward the marker and **gains height along the way**,
   reaching the marker's height as it arrives (not a climb first, then the move). Repeat with a target below A: it
   **loses height along the way**.

## 2. The rest of the target's colours (pilot off)

3. Point at A's own spot (the footprint under A) with Ctrl and sweep the height through A's current height: above and
   below it the marker is green; at A's own height it shows the pale "the current height" cue, never red. A click there
   does nothing.
4. Point at a place A cannot reach (behind a wall, across water with no way round): the marker is red with the reason,
   steadily, not flashing. Release Ctrl, point at reachable ground again: green at once.

## 3. One continuous flight (out of combat)

5. **Ascent:** about 8 m forward from just above the ground (0.5 m) to about 4.5 m: halfway along, A is about halfway up.
6. **Descent:** the same course back down.
7. **A corner:** a destination behind an obstacle (a rock, a building corner): the height keeps changing smoothly around
   the corner, with no jump or pause at it.
8. **A halfway Stop:** start a long climb and press the game's Stop (S) halfway. A stays at the height it reached (it does
   not finish the climb a moment later), and stays there for several seconds.
9. **A height key on the way:** start a long descent and press Page Up halfway. A rises a metre from where it was and
   flies on **level** to the point; the order's descent is not resumed.
10. **Pause:** start a climb and pause the game (space) halfway: nothing moves or changes height while paused; unpaused,
    the flight goes on to its point and height.
10a. **Hold the Wings icon during a climb.** A should continue forward at the height where the press began. Slide off the
    icon and release. A should resume climbing smoothly. With little route left, A may finish below the ordered height.
    Check that the arrival message gives the height reached. Repeat and release on the icon to land.

## 4. Turn-based combat (pilot off, then on)

11. **An exact-budget combat move:** on A's turn, aim at a point with a climb so that the label's cost is (nearly) all
    the movement left. Click: A flies there gaining height along the way and arrives at the point and height, and the
    movement left afterwards is (about) zero, never below.
12. **A halfway Stop in combat:** order a long climb and Stop halfway: the movement spent is about half the label's cost
    (the walk so far and the climb earned so far), not the whole of it.
13. With the pilot **on** (Ctrl+F10, out of combat, everyone landed), repeat 11 with a shallow climb (4 m forward, 2 m up:
    the label says about 19.7 ft, that is 6 m, where Sprint 07 said 26.2 ft) and with a steep one (2 m forward, 4 m up:
    about 26.2 ft, with a Fly check DC 20).
14. **A real Shift step after Ctrl:** on a fresh turn, hold Ctrl to aim, release it, then hold Shift and take the game's
    five-foot step. The step is the game's (Flight takes nothing from Shift).
15. **After that five-foot step:** hold Ctrl and aim again (also straight up or down at A's own spot). The label says
    that after a five-foot step this turn A cannot move further, also up or down (landing is still possible); it does not
    ask you to release the step mode.
16. **Hold, release and Stop on a climbing flight.** Aim roughly 8 m forward and 4 m up. Record the quote and movement
    available at the click. Hold Wings around 2 m along, release off the icon near 6.5 m, then Stop near 7 m. Record
    the distance travelled, rise, movement spent and remainder. With the pilot off, 7 m travelled plus 2 m gained
    costs 9 m. With the pilot on, a climb approved below the steep-climb threshold should stay within 45 degrees after release.

## Notes

Anything that looked wrong, with the area, the stack (Flight alone or with Call of the Wild, which version) and roughly
when.
