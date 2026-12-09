# S05-3 evidence: choosing a point and a height with the mouse

## What the player gets

With a flying party character selected:

1. **Pin the point.** Hold **Shift** over the floor: the game's own pointer position, snapped to the navmesh, is pinned.
2. **Set the height.** Move the mouse up or down: the target changes in whole metres, after a 12 px dead zone, at 40 px
   per metre, between 0.5 m and 9 m. Ground level is never a target. The pointer's motion accumulates, and it keeps
   going (80 px a second, two metres) while the pointer is pushed against the screen's top or bottom edge, so a point
   pinned near an edge still reaches every height.
3. **Read the preview.** It shows:
   - the character's own route from its movement agent, in green;
   - a ring at the pinned point;
   - a vertical line up to the endpoint;
   - a label with the height and the cost, or the refusal in red. The label is kept on screen.
4. **Fly or cancel.** A left click while Shift is held commits one order. Releasing Shift or pressing Esc cancels.

**How the order is carried out.** The order runs as previewed:
- out of combat, the climb first, then the move along the route;
- in turn-based combat, the move first and the climb on arrival ("climbs on arrival" in the label);
- a descent after the move;
- pointing at the character's own spot changes only the height.

Height changes use the panel's command path. Moves are native forced paths, walked as two-point segments in and out of
combat, each next one ordered on arrival at its waypoint. In turn-based combat each segment is charged natively. At the
click, the route is searched again and must match the one shown piece for piece, and the movement left is read again.

**Reachable points only.** A pinned point outside the character's own connected navmesh region is "no route", whatever
the game's route search returns.

**Whose order it is.** The order is the player's current instruction only until something else is asked of the
character. The game's Stop or Hold, any interruption of its commands, or any command Flight did not issue ends it there:
no later move, no next segment, no height change on arrival. The same holds for a click still waiting for its route.
A height command given meanwhile (a key, the panel, the Wings icon) keeps its own height: the climb or descent on
arrival, quoted from the height the order was given at, is not made.

**One order at a time.** While a character's order is still being carried out, a new one for that character is shown
red and refused, in the preview as at the click. Another flyer can be ordered meanwhile.

**Only in ordinary play.** The gesture, the preview, a click waiting for its route and every later step need the game's
normal or paused play, as the keys and the panel do.

**The game's clicks.** While Shift is held with an eligible flyer, the game's pointer does not tick, so no click issues a
ground order.

## Native evidence

The final build is `f7193cd`, DLL `1b066e51…`. On it, with Flight alone and with Call of the Wild 1.14.4c-2.1:
- `s05-aim-open`: `20261209T204740Z` and `205123Z`, 31 of 31 each;
- `s05-transition-open` (owner review 3): `20261209T205553Z` and `205803Z`, 8 of 8 each.

This build is the combined candidate: it carries S05-1 and S05-2 as well. On it, both stacks also passed:
- `s05-source-stack`: `20261209T210119Z` and `210326Z`, 13 of 13 each;
- `s05-toolbar-open`: `20261209T210611Z` and `210908Z`, 20 of 20 each.

Where the figures come from: the cases of owner review 3 are from `193158Z`, `193613Z`, `194127Z` and `195923Z` on
`de651b8` (DLL `584ade8c…`); those of owner review 2 from `174223Z` and `174705Z` on `e48b46e` (31 of 31); the rest
from `160359Z` and `160732Z` on `1f207f2` (29 of 29). Every one of those checks passed again on the final build. Two figures changed with the final build, because the route is
no longer re-snapped: around the gap the route is 5.0 m (it was 5.3 m), quoted 6.00 m, and 5.97 m and 5.94 m were
spent; the owner's example spent 5.99 m in both runs.

Earlier builds passed the checks they had: `de651b8` (DLL `584ade8c…`), `e48b46e` (DLL `c31f2b30…`), `1f207f2` (DLL
`905084f2…`) and `db82344` (DLL `d22ce8c0…`; `143718Z`, `143105Z`, 26 of 26). The screenshots are from `160359Z`.

### The gesture and the order

| Step | Observed |
|---|---|
| Preview | Shift on a point 4 m ahead, mouse up 2 steps: a 4.0 m native route, target 5.0 m, climb-then-move, "5.0 m · free out of combat" (`aim-a01-preview-climb-move.png`) |
| Climb and move | One click: A climbed to a measured 5.0 m and arrived at the point along the previewed route, with one native move order. The game's pointer was held on the click frames |
| Move and descend | Arrived, then descended to 3.0 m; A held 5.0 m until arrival. The game reported this ordinary arrival as `Interrupt`, and nothing else had been asked of A |
| Vertical only | Shift on A's own ground point, mouse up 3 steps: the height alone changed, to 6.0 m, with no move order |
| Cancel | Releasing Shift, and Esc, each cleared a drawn preview: no event, no order, no movement, height 3.0 m |
| Input | 4,514 gesture frames read from injected input, 0 from the game's input |

### Owner review, finding 2: whose order it is

The game's Stop here is the selection manager's own Stop, the call the Stop button makes.

| Case | Observed |
|---|---|
| Stop before the move after a climb | A climb with a move was committed; Stop was pressed before the move was ordered. No move was ever ordered, A did not move, and the climb to 5.0 m stood: "the order was stopped; the move was not made (the climb stands)" |
| A newer order in that window | The same order, then an ordinary move order elsewhere. Flight ordered no move to its own target; A followed the newer order and ended 6.5 m from Flight's target (4.0 m at the start): "the order was replaced by a newer order" |
| Stop inside the arrival tolerance | A move with a descent; Stop was pressed while A was still moving, 0.136 m from its point (0.138 m with Call of the Wild). A ended 0.06 m from the point, and the descent was not made: "the order was stopped; the descent was not made" |
| Stop while the click waited for its route | Stop was pressed after the click and before its route search returned. Nothing was committed: no climb, no move, height 3.0 m: "flight order cancelled: the character was stopped" |
| A height key during the move | A move with a descent from 5 m to 3 m; the key command climbed to 6.0 m after 0.5 m of travel. A arrived at its point and stayed at 6.0 m: "the character's height was changed since the order; the descent was not made" |
| Commands interrupted early in a move | A move with a descent, its commands interrupted after 0.7 to 0.9 m: "the order was stopped; the descent was not made", and A stayed at 5.0 m |
| The game stopping the character itself | One out-of-combat flight ended 3.8 m short of its point each run: the area's own scripted control lock interrupted the character's commands there (the cutscene command that locks controls). Flight ended the order: "the order was stopped; the rest of the move was not made" |

### Owner review 3, finding 1: the route is the pathfinder's own, and ends on the destination's own node

A finished search is accepted by `AimRoute.Accept`, which has no game types and is tested offline:
- the path must end on the node the pinned point was snapped to: the search's own end node, or the last node of its
  node list, or failing both its last point within 0.25 m, in three dimensions, of that node's own surface;
- the pathfinder's points are kept as they are, and only the last is set to the pinned point;
- no point of the route is looked up again. The unrestricted nearest-node lookup of every route point is gone.

**Offline.** Two nodes one above the other, with a lookup that prefers the wrong one: a path ending on the floor above,
exactly over the pinned point, is refused; an accepted route keeps the pathfinder's points and the pinned end; a last
point 2 m off the destination node's surface is refused.

**Native, how the searches were judged** (run `193158Z`; `193613Z` agrees):

| Search | Count | End node | Last point from the destination node |
|---|---|---|---|
| Out of combat (`ABPath`) | 82 | the destination's own node | 0.000 m |
| Out of combat (`ABPath`) | 3 | another node | 0.002 m |
| Turn-based combat (`ABPathWithClearance`) | 26 | another node, by its end node and by its node list | at most 0.03 m |

In turn-based combat the game's path never names the destination's node, so there the decision rests on the surface
test. A point on another floor is metres from the destination node's surface.

### Owner review 3, finding 2: a transition ends the order inside itself

`FlightApi.OnAreaBeginUnloading` resets the aim (its moves interrupted, its legs, gesture and preview dropped), cancels
the Wings action, closes the gamepad mode, hides the panel and only then releases the flyers, all inside the unload
callback. Beyond the area unload, every release of a flight by the controller ends that unit's order in the same
call: a landing, real-time combat starting, the combat mode changing, a lost source, another writer.

Scenario `s05-transition-open`, runs `194127Z` and `195923Z`:

| Case | Observed |
|---|---|
| The area unloading during a running segment, with a preview shown | A flew a move with a descent from 5 m along the 5-point route around the gap. After 1.0 m, with a preview shown for another point, the game loaded another area (`Game.LoadArea`, no autosave). Read by the product inside the unload callback, 3 frames after the load call: before its cleanup an aim, one leg and one unfinished move of Flight's; after it no aim, no leg, no unfinished move, and the pointer free. In the destination area A did not move, held no height, and nothing more was ordered |
| Real-time combat starting on the way | In the destination area, turn-based mode off, A flew a move with a descent; after 1.1 m an enemy was spawned and combat started. The order ended with the forced landing: "the flight ended (CombatStarted); the descent was not made". Its move was finished, A went 0.12 m farther and stood 5 m from its point, landed, and no later segment or descent of the order followed |

Not exercised natively: the combat mode switching to real time during a turn-based fight, which releases through the
same call.

### Owner review 4: a release announces its start, once, whatever follows

The order used to end on the controller's outcome events ("released", "release-pending"). A release requested from
inside another controller operation is queued: its record was marked releasing silently, and if its restoration then
stayed pending, no event was raised at all, so the order was not ended in that call.

The controller now raises `ReleaseStarting` once per flight, the first time its record enters the releasing state.
Every such assignment goes through one helper, the queued path included. `FlightApi` ends the unit's order on that
event as well as on the outcome events, so ending an order does not depend on the restoration succeeding. The start
event is a separate controller event, so the recorded event stream is unchanged.

**Offline** (`FlightControllerTests`):
- a release of every flight requested from inside another flyer's altitude change, with one flyer out of the scene:
  both release starts are announced before the request returns, while no outcome event has been raised for the flyer
  that cannot be placed;
- that record stays pending through two ticks and another release request, with one start event per flight in all,
  and completes once the unit can be placed;
- an ordinary landing announces its start before its outcome.

**Native.** The transition scenario passed again on both stacks on the final build (the runs above). It does not reach
the queued branch itself; that branch is covered by the offline test.

### Owner review 2, finding 2: an order that ends stops its own move

Both cases ran on the 5-point route of 7.3 m around the natural gap in the navmesh, from the point before it.

| Case | Observed |
|---|---|
| The inventory window opened after travel began | A move with a descent from 5 m; the window was opened after 1.04 m of travel, on the first segment. Flight's native move was finished (interrupted) at once, inside the window. After the window closed A had moved 0.10 m more and then stood still, 3.0 m from its point. No later waypoint was ordered and A stayed at 5.0 m: "the game left ordinary play; the descent was not made" |
| A command queued during a segment | A move alone; after 1.04 m of travel an ordinary move order back to the start was added to the character's queue (`AddToQueue`, which does not itself stop a running move). Flight's move was finished one frame later, A went no farther towards Flight's point (0.02 m), no later waypoint was ordered, and the queued command ran and brought A back to the start: "the order was replaced by a newer order; the rest of the move was not made" |

The rule is general: whenever a pending leg is dropped, for any reason, Flight's own native move is interrupted if it
is not finished.

### Owner review 2, finding 3: the region check judges the destination's own node

The pinned point is snapped to one navmesh node when Shift goes down. That node is kept, and the region check compares
it with the node under the flyer. Nothing else is looked up for the destination.

| Case | Observed |
|---|---|
| The point's own triangle cut off after its preview (turn-based combat) | A point 6.8 m away was pinned while connected: "6.0 m (climbs on arrival) · costs 25.6 ft of 32.8 ft left". With Shift still held, the harness cut that point's own triangle off from its 4 neighbours (region 2 against the flyer's 1). The click was refused, "no route to that point", with nothing ordered, spent or changed. A fresh preview of the point was red with the same reason |

The preview itself stayed green between the cut and the click: its route is searched again at the click, not every
frame.

**Not built: a cut-off destination under or over a connected node.** The review asked for a regression with a
disconnected destination vertically aligned with a connected node on another floor or graph. The test area cannot give
one. It is a single level; its second graph (a grid graph) is never the flyer's; and a point looked up 3 m to 12 m
above an open spot of the floor returned the flyer's own graph and region every time (run `20261209T173315Z`). The
earlier refusal of a point at flight height (run `154841Z`) was therefore not reproduced by height alone, and its
cause is not established. The second lookup is removed from the product, so no other node can stand in for the
destination's.

### Owner review, finding 3: only in ordinary play

The window is the game's own inventory window, opened by the event its hotkey raises. It puts the game in its
full-screen interface mode.

| Case | Observed |
|---|---|
| The window opened while the preview was shown | The preview was cleared ("flight order cancelled: the game left ordinary play"), the pointer was no longer held, and nothing was ordered |
| Shift pressed while the window was open, and kept down through its closing | No preview and no hold on the pointer, in the window or after it. Pressed again afterwards, the gesture worked |
| The window opened while a click waited for its route (turn-based combat) | The click's route search was pending when the window opened. The order was never carried out: nothing ordered, nothing spent, height and place unchanged |
| The interface under the pointer | Shift pressed over the interface started nothing. A click over the interface during an aim committed nothing, and the aim stayed |

### Owner review, finding 4: the screen's edges

Screen 1600 × 900.

| Case | Observed |
|---|---|
| Pinned 80 px under the top edge, at 3 m | The pointer's own travel (79 px) is worth 5 m; the first reading, a sixth of a second after reaching the edge, was 6 m. Held against the edge for 1.1 s, the target reached 9.0 m. The pin had not moved, the label was wholly on screen, and the order arrived at the point at a measured 9.0 m (`aim-a03-edge-top-9m.png`) |
| Pinned 60 px over the bottom edge, at 9 m | The pointer's own travel gave 7 m. Held against the edge for 2.4 s, the target reached 0.5 m. The pin had not moved, the label was on screen, and the order arrived at the point at a measured 0.5 m |

### Owner review, finding 5: a busy character

The quote carries the refusal, so the label shows it before the click (offline test). There is no dedicated native
check. It was seen natively in a discarded run (`20261209T142357Z`): a new order during another's move showed "refused:
the previous flight order is still being carried out; wait for it, or stop the character first" in the preview and was
refused at the click.

### Routes: several points, around an obstacle, and no route

The area's navmesh was surveyed in the run: one walkable region (913 triangles) with nine gaps along 24 rays within
45 m, six of them with a route around.

| Case | Observed |
|---|---|
| Out of combat, routes with several points | A flew a 3-point route of 12.3 m (2 segments), then a 5-point route of 7.3 m around a natural gap in the navmesh and back (4 segments each way). Each arrived within 0.05 m of its point. The flown track stayed within 0.09 m, 0.22 m and 0.33 m of the previewed route; out of combat the character rounds its corners a little |
| Turn-based combat, around the gap | From 4 m back, the owner's example brought A to the point before the gap. On the next turn, an order to the point behind it: a 4-point route of 5.31 m and a climb from 5 m to 6 m, quoted 6.31 m with exactly that left. The native move orders' targets were the route's three waypoints, in order. A stayed on the previewed route (deviation under a millimetre), held 5.0 m until arrival, arrived on the point and climbed to 6.0 m (`aim-a04-route-around-obstacle.png`; the route lines are hidden under the tree canopy there, the label shows) |
| No route, then a valid order (out of combat) | A point 4.5 m away that the pathfinder could not reach was shown "5.0 m · refused: no route to that point" (`aim-a05-no-route.png`); the click was refused with nothing ordered, moved or changed. The next order, to a reachable point, was carried out |
| No route (turn-based combat) | See the region check above: a point whose own triangle was cut off was refused at the click and in a fresh preview. Without the region check the game's turn-based search drew a straight route to such a point and A flew there (runs `141653Z`, `142357Z`). On the earlier build `1f207f2`, a point cut off before it was pinned was shown refused from the start |

**Test setup for the "no route" cases.** The area's navmesh is one connected region, so every point the pointer can
give is reachable. The harness cut one navmesh triangle off from its neighbours (links removed both ways through the
pathfinder's own work queue, regions flood-filled: region 2 against the flyer's 1) and put the links back afterwards.

### Movement spent against the quote

The quote is the most an order spends. The height change is charged in full; the walk is charged as walked, and the
game stops a move a little short of its point.

| Order (turn-based) | Quote | Left at the click | Spent, Flight alone | Spent, with Call of the Wild |
|---|---|---|---|---|
| The owner's example: 4.0 m route, climb 3 m to 5 m | 6.00 m | 6.001 m | 6.00 m (5.996) | 5.96 m |
| Around the gap: 5.31 m route, climb 5 m to 6 m | 6.31 m (6.32 m) | the quote plus 1 mm | 6.29 m | 6.29 m |

Across this sprint's runs of the owner's example the spend has been between 5.83 m and 6.00 m. With a metre less than
the quote, it was shown red and refused before either leg, with height and movement unchanged
(`aim-a02-preview-refused.png`). The harness requires the spend to be no more than the quote and within 0.2 m under it
per segment.

A plan allowed in its preview was refused at the click after the turn's movement was debited in between.

**Input tier.** The product's own per-frame read of Shift, the pointer, the left button, Esc and whether the pointer is
over the interface, replaced by the harness each frame, with the world point under the pointer given on the floor, as
the game's pointer gives it. No physical mouse. The height key is Flight's own key command path, called by the harness.

The turn-based figures used the engine's own movement cooldown as test setup, to set the movement left exactly.

## Native findings on the way

Runs `20261208T234818Z` to `20261209T042129Z`:

- Frames without injected input fell back to the game's input, so the harness now supplies input every frame.
- The game ends an arrived airborne forced-path move with `Interrupt`. Arrival is judged by distance (within 0.15 m,
  nothing newer, nothing else asked of the character).
- In turn-based combat:
  - route searches complete without the agent's callback, so the search is read back after 5 frames;
  - a blocking path wait broke later searches;
  - multi-point forced moves ordered by Flight never started, and two-point forced segments do, so the route is walked
    in segments;
  - the game briefly reads as out of turn-based mode right after a move, so the climb waits for the mode.

Runs `20261209T134026Z` to `155730Z`, for the owner review:

- **A walkable route refused as blocked.** A straight-line trace of each route piece along the navmesh, added after
  review round 5, refused a 34 m route the pathfinder had just found again ("the route is blocked now", run `135112Z`).
  The trace is gone. The click's fresh search must now match the shown route in step: every 0.25 m along, the two are
  within 0.4 m of each other, with the same end, length and course as before.
- **A wrong first diagnosis.** A flight that ended 4 m short of its point was first read as a multi-point move failing
  at a corner. It was ended by the area's own scripted control lock (above). Routes are walked in segments out of
  combat all the same, so one mechanism carries every order.
- **Turn-based route search.** In turn-based combat the game's route search drew a straight route to a navmesh triangle
  whose neighbours were flagged unwalkable, and to one whose links were removed, and the character flew there. The
  region check now refuses such a point before any route is accepted.
- **The region check and a point's height.** With the harness giving its points at flight height, the first region check
  refused an ordinary point (run `154841Z`). A second lookup at the flyer's ground height was added, and the harness
  was corrected to give its points on the floor, as the game's pointer does. The owner's second review showed the
  second lookup could validate a different node; it is removed, and the check now judges the snapped node itself.
- **The window changed size during a run.** In run `173315Z` the game window went from 1600 × 900 to 1920 × 1080
  mid-run, and the edge case's fixed pointer height was no longer at the edge. The case now follows the window's
  current height.
- **Runs lost outside Flight.** Each rerun on the same build was clean:
  - `20261209T143026Z` crashed while loading the save, inside the game's own achievements library, before any scenario
    step;
  - `162029Z` and `194336Z` saw the game exit by itself with code 0 at startup, before the scenario began;
  - `194614Z` (`s05-source-stack` with Call of the Wild) ran with the game world stalled: a plain move ordered by the
    harness did not move, an area effect held nobody, and combat never became turn-based. The cause was not found.
  - `202721Z` saw the game exit by itself at startup as well;
  - `202734Z` (`s05-aim-open` with Call of the Wild, on `3043b75`, the same DLL as the final build) passed 30 of 31: one
    turn-based preview showed a transient "no route" (see Limits), which left the harness with the wrong budget for
    the route around the gap. The harness now asks for that route once more if it is missing; in the final runs it
    was not needed.

## Review

Owner review, 2026-12-09: four medium findings on this PR, answered in `f97b5c2` (2 to 5) and `b1f5c5f` (routes), with
the native cases above.

Owner review 2, 2026-12-09: two medium findings on this PR, answered in `70fff35`:
- ending an aimed order left its native move running;
- the region guard's second lookup could validate a node other than the destination's.

The review that first raised the first of these did not reach this session; only the five-item review and this one
did.

Owner review 3, 2026-12-09: two medium findings on this PR, answered in `9410949` (with `06ef744` and `de651b8`):
- the accepted route could be re-snapped onto another floor or graph, and its end was checked horizontally only;
- an area unload released the flyer without synchronously cancelling its order.

Owner review 4, 2026-12-09: the two findings above cleared; one medium finding remained, answered in `3043b75`: a
release queued from inside another operation that then stays pending raised no event, so the order was not ended in
that call.

Codex, read-only and confined to the worktree:

| Round | Blocking | Medium | Low | Answered in |
|---|---|---|---|---|
| 1 | 2 | 7 | 1 | `439a4ee` |
| 2 | 1 | 4 | 2 | `e0cf672` |
| 3 | 3 | 4 | 1 | `dabdd1c` |
| 4 | 2 | 3 | 1 | `e1ac59f` |
| 5 | 2 | 2 | 2 | `e152bba` |
| 6 (after the owner review) | 1 | 5 | 1 | `c626dbb`, `57c0c77`; S05-2's in `ebf7aa1` |

Round 6, not taken:
- **A direct interruption of Flight's own move command as a stop.** The game ends an ordinary arrival that way, so the
  two cannot be told apart there. The game's Stop, Hold and order paths all go through the hooked calls.
- **Separate horizontal and vertical debits at exactly the quote.** The spend is checked as a whole: never over the
  quote, within 0.2 m under it per segment.
- **A tighter connector tolerance.** The connector from where the character stands (within 0.15 m of a waypoint) to the
  next waypoint must stay within 0.3 m of the approved route, as before.

Not re-reviewed by Codex after round 6.

## Limits

- **No physical mouse.** The Shift gesture, pushing against a real screen edge, the drawn line's readability and the
  camera behaviour need the owner's check. With the game's edge scrolling on, the camera may scroll while the pointer
  is held against an edge; the pinned point does not move.
- **Stop and Hold.** Stop was exercised through the selection manager's own Stop. Hold, and the physical button or key,
  were not.
- **Other interface modes.** The inventory window was exercised: during a preview, during a pending click, and during
  travel. Dialogue, the menu and cutscenes use the same guard and were not exercised, except the area's scripted
  control lock, which ended an order.
- **A cut-off destination under or over a connected node.** Not built natively (see above). The route-acceptance rule
  for stacked floors is tested offline; a multi-level native area remains a qualification gap.
- **Turn-based paths and node identity.** In turn-based combat the game's path never named the destination's node, so
  acceptance there rests on the last point lying on that node's surface (within 0.25 m; measured at most 0.03 m).
- **The combat mode switching to real time.** It ends the order through the same call as real-time combat starting, and
  was not exercised natively.
- **A queued release that stays pending.** Covered offline only; no native scenario reaches that branch.
- **A transient "no route" in turn-based combat.** Seen once (run `202734Z`): one preview of a reachable point showed
  "no route" straight after the test raised the movement left, and the next preview found the route. The cause is not
  established. Aiming again clears it.
- **The preview after the navmesh changes.** The preview's route and region are checked when the route is searched, and
  again at the click, not every frame. A point cut off while Shift is held stays green until the click refuses it.
- **No natural unreachable point.** Both "no route" cases needed test setup in this area.
- **Stops near a point.** A move that ends on its own within 0.15 m of a waypoint or of its point counts as arriving
  there. A stop the player asks for never does.
- **Busy.** A new aimed order for a character whose order is still being carried out is refused, not substituted. Any
  ordinary order, or Stop, ends the earlier one. No dedicated native check.
- **Preview under tree canopy.** The world-space route lines can be hidden under foliage; the label is still drawn.
- **Real-time combat.** Flight's orders are refused there, as before.
- **Controllers.** The controller keeps its own path: destination by the game's controls, height by the panel's D-pad
  flight mode.
