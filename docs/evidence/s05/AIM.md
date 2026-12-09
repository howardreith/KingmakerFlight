# S05-3 evidence: choosing a point and a height with the mouse

## What the player gets

With a flying party character selected:

1. **Pin the point.** Hold **Shift** over the floor: the game's own pointer position, snapped to the navmesh, is pinned.
2. **Set the height.** Move the mouse up or down: the target changes in whole metres, after a 12 px dead zone, at 40 px
   per metre, between 0.5 m and 9 m. Ground level is never a target.
3. **Read the preview.** It shows:
   - the character's own route from its movement agent, in green;
   - a ring at the pinned point;
   - a vertical line up to the endpoint;
   - a label with the height and the cost, or the refusal in red.
4. **Fly or cancel.** A left click while Shift is held commits one order. Releasing Shift or pressing Esc cancels.

**How the order is carried out.** The order runs as previewed:
- out of combat, the climb first, then the move along the route;
- in turn-based combat, the move first and the climb on arrival ("climbs on arrival" in the label);
- a descent after the move;
- pointing at the character's own spot changes only the height.

Height changes use the panel's command path. Moves are native forced paths. In turn-based combat they are walked as
two-point segments, each charged natively. At the click, the route is searched again and the movement left is read
again.

**The game's clicks.** While Shift is held with an eligible flyer, the game's pointer does not tick, so no click issues a
ground order.

## Native evidence

Runs `20261209T042835Z-s05-aim-open` (Flight alone) and `20261209T043025Z-s05-aim-open` (with Call of the Wild
1.14.4c-2.1) passed every check, on build `132eb09`, DLL `185f91a3…`. Figures below are from `042835Z`.

After review rounds 4 and 5, the final build `e152bba` (DLL `f0717b8c…`) passed every check again:
- `20261209T052804Z` (alone) and `053003Z` (with Call of the Wild);
- the turn-based budget set to exactly the quote (6.001 m at the click) and spent once (5.83 m and 5.86 m);
- A held 5.0 m throughout the descent move until arrival;
- each cancel came after a drawn preview.

This build is the combined candidate: it carries S05-1 and S05-2 as well. On it, `s05-source-stack` (`053255Z`,
`053427Z`) and `s05-toolbar-open` (`053644Z`, `053843Z`) also passed on both stacks.

| Step | Observed |
|---|---|
| Preview | Shift on a point 4 m ahead, mouse up 2 steps: a 4.0 m native route, target 5.0 m, climb-then-move, "5.0 m · free out of combat" (`aim-a01-preview-climb-move.png`) |
| Climb and move | One click: A climbed to a measured 5.0 m and arrived 0.01 m from the point. The flown track stayed within a micrometre of the previewed route, with one native move order. The game's pointer was held on the click frames |
| Move and descend | Arrived 0.04 m from the point, then descended to 3.0 m |
| Vertical only | Shift on A's own ground point, mouse up 3 steps: the height alone changed, to 6.0 m, with no move order |
| Cancel | Releasing Shift, and Esc, each cleared the preview: no event, no order, no movement, height 3.0 m |
| Interruption | A move with a descent, interrupted after 0.83 m of motion: the descent was skipped ("the move was interrupted"), and A stayed at 5.0 m |
| The owner's example, turn-based | A 4.0 m route and a climb from 3 m to 5 m quote 6.0 m (19.7 ft). With a metre less left (16.4 ft) it was shown red and refused before either leg, with height and movement unchanged (`aim-a02-preview-refused.png`). With the quote left it arrived at the point at 5.0 m and spent 5.86 m once (the quote was 6.0 m; the walked segment was a few cm short of the route length) |
| Budget changed after the preview | On A's next turn, a 1 m climb shown allowed; the turn's movement then debited to 0.5 m; the click on the next frame refused it, with height and movement unchanged |
| Input | 1,523 gesture frames read from injected input, 0 from the game's input |

**Input tier.** The product's own per-frame read of Shift, the pointer, the left button and Esc, replaced by the harness
each frame, with the world point under the pointer given as the game's pointer would give it. No physical mouse.

The turn-based figures used the engine's own movement cooldown as test setup, to set the movement left exactly.

## Native findings on the way

These are runs `20261208T234818Z` to `20261209T042129Z`:

- Frames without injected input fell back to the game's input, so the harness now supplies input every frame.
- The game ends an arrived airborne forced-path move with `Interrupt`. Arrival is judged by distance (within 0.15 m,
  nothing newer).
- In turn-based combat:
  - route searches complete without the agent's callback, so the search is read back after 5 frames;
  - a blocking path wait broke later searches;
  - multi-point forced moves ordered by Flight never started. The game's own ground order did not follow the route, and
    two-point forced segments do start, so the route is walked in segments;
  - the game briefly reads as out of turn-based mode right after a move, so the climb waits for the mode.

## Review

Codex, read-only and confined to the worktree:

| Round | Blocking | Medium | Low | Answered in |
|---|---|---|---|---|
| 1 | 2 | 7 | 1 | `439a4ee` |
| 2 | 1 | 4 | 2 | `e0cf672` |
| 3 | 3 | 4 | 1 | `dabdd1c` |
| 4 | 2 | 3 | 1 | `e1ac59f` |
| 5 | 2 | 2 | 2 | `e152bba` |

## Limits

- **Stops near a point.** A move that stops within 0.15 m of a waypoint or of its point counts as arriving there. The
  next segment, or the height change, then follows from that spot.
- **No physical mouse.** The Shift gesture, the drawn line's readability and the camera behaviour need the owner's
  check.
- **Real-time combat.** Flight's orders are refused there, as before.
- **Unreachable destinations.** "No route" is covered offline and in the label wording. A natively unreachable pin was
  not set up.
- **Long turn-based routes.** In turn-based combat a long route with many corners is walked segment by segment. Only an
  open-field route (one segment) was exercised natively.
- **Obstacles.** A route around an obstacle was not exercised natively.
- **Controllers.** The controller keeps its own path: destination by the game's controls, height by the panel's D-pad
  flight mode.
