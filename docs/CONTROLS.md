# Flight controls (experimental)

Kingmaker Flight 0.0.x is an experimental prototype. A party character with active Wings can take off, hold a chosen
height while it moves along its ordinary ground route, change height and land. With the Call of the Wild mod
(1.14.4c), whose rewritten Wings Flight recognizes, too. Flight recognizes the 13 toggled
`BuffWings*` buffs and the mutagen's wings (`FLIGHT-SOURCE.md`). Red Draconic Wings is the one played end to end. The
mutagen's lifetime and a Fly spell are not qualified. In turn-based combat every height change costs movement. A flying
humanoid holds a hover stance (see `HOVER-POSE.md`).

## The Wings icon

The quickest way to fly is the character's own **Wings** ability on the action bar. The game places it there when the
character gains Wings.

- **Take off.** Click the icon while the character is on the ground: it takes off to 0.5 m, the lowest height Flight
  holds. Climb from there with the mouse (hold Ctrl) or the keys.
  - If the Wings are switched off, the same click switches them on and takes off. One click is enough, and the
    ability's own requirements still apply.
  - Out of combat the takeoff is free. In turn-based combat it costs its 0.5 m (1.6 ft) of movement, and is refused,
    with nothing changed, if less than that is left.
- **Land.** Click it again in the air to land, at the landing's cost. The Wings stay on.
- **Lit icon.** The icon is lit only while the character is flying. Visible wings on the ground do not light it.
- **Hover hint.** Hovering the icon shows what the next click does and what it costs, or why it would be refused.
  For example: "Click to take off to 0.5 m. Costs 1.6 ft of movement; 40 ft left this turn." The game's own Wings
  tooltip still appears beside it.
- **Busy.** Right after a takeoff or landing the icon is busy for a moment, so a double click never takes off and lands
  again.
- **Refused clicks.** A refused click (too little movement, another character's turn) says why. Nothing changes: height,
  Wings and movement stay as they were.
- **Held click.** A press is bound to what the icon showed when the button went down. The click does nothing, and says
  so, if any of these changes before you let go:
  - the selection;
  - the button itself (the bar was rearranged under it);
  - what the click would do (a key took the character off meanwhile, so the click would now land);
  - whether the click was refused (a click the icon showed as refused when you pressed stays refused, even if the
    reason has gone by the time you let go);
  - the character's height or the cost (a key changed the height meanwhile).

  Click again to give the order you mean.
- **Other characters.** The icon works only for your own party characters with recognized Wings. Every other icon
  behaves as before.

Flight never switches on, takes off or lands when a character gains Wings, loads or redraws the bar: only a click does.
The icon, the mouse, the keys, the controller and the diagnostic panel all use the same orders, costs and refusals.

## Choosing a point and a height with the mouse

With a flying character selected:

1. **Pin the point.** Point at the floor where the character should go, and hold **Ctrl**. The point under the
   pointer is pinned.
2. **Set the height.** Move the mouse up to climb or down to descend. The target changes in whole metres, after a small
   dead zone, between 0.5 m and 9 m. The pinned point stays put while you do this.

   If the pointer reaches the top or bottom edge of the screen before the height you want, keep pushing against that
   edge: the height keeps changing, about two metres a second, until you move the pointer back. A point pinned near an
   edge can therefore still reach every height. While you are setting an aim the pointer at the screen's edge does not
   scroll the camera (the game's screen-edge scrolling stands aside until the click or until Ctrl is released), so the
   view stays on the point you are aiming at.
3. **Read the preview.** The destination is the point in the air. In green it shows:
   - the marker at that point: a level ring with an upright diamond in it, at the height chosen;
   - a thin vertical line down from it;
   - a faint footprint ring on the ground under it, at the pinned point;
   - a label beside the marker with the target height and the cost, for example "5.0 m · costs 19.7 ft of 40 ft left", or
     "free out of combat".

   Out of combat nothing else is drawn: no line runs from the character across the ground or through the air. The
   character still flies its own ground route to the point (around rocks, walls and gaps), and a point it cannot reach
   is still refused; the route is just not drawn. In turn-based combat the route is drawn as well, because its length is
   what the turn's movement pays for.

   A plan that would be refused turns red and says why: no route (the point cannot be reached on foot from where the
   character is), another character's turn, not enough movement left, or the character's previous flight order still
   being carried out. The label stays on screen even when its endpoint
   is above the view.

   While nothing has decided the plan yet, the marker and label take a quiet pale colour instead of green or red: just
   after Ctrl goes down while the route is still being found ("finding the route..."), while it is found again after the
   character has drifted, and when you point at the character's own spot at its own height ("the current height: move
   the mouse up or down"). Changing only the height keeps the route that was found: the cost, risk and turn's end are
   worked out again, but the route is not searched again, so sweeping the height up and down stays green. A click on the
   pale cue does nothing.

   The route is the game's own answer for that character. The game answers one route question at a time for each
   character, and in turn-based combat it asks one of its own for the acting character whenever the pointer has moved
   (to predict what a click would do). When that pushes Flight's question aside, Flight asks again, up to four times,
   instead of reporting "no route" or showing a route that was never smoothed; if the character is busy working out a
   move of its own for longer than that, the label says so with the pale cue (not red) and Flight asks again by itself a
   moment later.
4. **Fly or cancel.** Click while still holding Ctrl to fly there. Release Ctrl first, or press Esc, to cancel. Nothing
   moves and nothing is spent.
5. **Confirmation.** After the click the marker stays at the point in the air, in a paler green, until the character has
   arrived and finished its height change (a height change alone is confirmed for a second). It goes at once if the order
   is stopped or replaced, the flight ends, or you select someone else.

**How the order is carried out.** The order follows the route the preview showed:
- out of combat, a move with a height change is one continuous flight: the character travels toward the marker and
  gains or loses height along the way, in step with the distance it has covered along the route (halfway along the
  route, halfway up), around corners too;
- in turn-based combat (this build), the move is made first and the climb on arrival, and the label says "(climbs on
  arrival)"; a descent is made after the move;
- a move at the character's own height is level travel, and pointing at the character's own spot changes only the
  height.

A route with corners is flown one straight piece at a time, in and out of combat.

If the flight is stopped, replaced by another order or interrupted, the character keeps the height it has reached:
nothing more of the climb or descent is made afterwards. Pausing the game only halts the flight: nothing moves or changes
height while paused, and unpaused the flight goes on to its point and height. A height key (or the panel) during the
flight is the newer instruction about height: the flight stops changing height there and goes on level to its point.
Pressing the Wings icon holds the height for as long as the button is down (the character flies on at that height);
its click then decides, and a press let go without a click lets the flight go on, making the rest of the climb or
descent over the rest of the way from the height held (no steeper than 2 m up or down for each metre forward, or the
order's own slope if that is steeper; let go too late for that, the flight ends below or above its marker). On arrival only
the last few centimetres of height may be made up, measured from the height the character actually has, never a large
jump.

At the click the route is searched again. If it has changed, the order is refused with that reason: aim again. (In
turn-based combat the preview then draws the new route; out of combat no route is drawn.)

**One order at a time.** While a character's flight order is still being carried out, a new one for that character is
shown red and refused: wait for it, or stop the character first. Another flying character can be ordered meanwhile.

**Stopping or changing your mind.** The order is yours only until you ask something else of the character. It ends at
once, with whatever was already done, when:
- you press the game's Stop or Hold;
- you give the character any other order;
- the game itself stops the character (a scripted event, for example).

Nothing more of it happens after that: no later move, no next piece of the route, and no climb or descent on arrival,
even if the character had almost reached the point. A click that has not started yet is cancelled the same way. If
the character was still flying a piece of the route, it stops there.

Opening the inventory or another full-screen window, the menu, a dialogue or a cutscene while the character is on its
way ends the order the same way: the character stops where it is, and does not go on when the window closes.

Leaving the area, or anything that lands the character (a real-time fight starting, the Wings ending), ends the order
at that moment too. Nothing of it carries over into the next area or goes on after the landing.

**Changing height on the way.** If you give the character a height command yourself while it is flying to the point (Page Up
or Page Down, the panel, the Wings icon), that is the newer instruction about height, also if it was refused (Page Up
at the ceiling). The climb or descent that was to
follow on arrival is not made, also if a second key has brought the character back to the height it started from; the
order's marker, which stood at the old target height, goes at once, and the move itself goes on. The key's own message
(what it spent, or why it was refused) stays on the display; when the order ends, its line is added underneath
("a height command was given since the order; the climb was not made").

**What a click approves.** The click approves the order on the label as it stood when the button went down: from the
height the character has, those legs, at that cost. The game then checks the route once more, which can take a moment (at most a second and a half). In that
moment:
- a height command (a key, the panel, the Wings icon), carried out or refused, cancels the click. The order is not
  made from the new height: it would, for example, move and then descend back to the old height, undoing what you just
  asked and charging for it. The command's own message stays on the display as it is (the height and the movement it
  spent, or the reason it was refused), with one line added under it: "Pending flight order cancelled.";
- if the character has shifted a little (up to 10 cm; farther and you are asked to aim again), the route's first piece
  is measured again from where it stands. A cost that fell, or stayed, is the approved order. A cost that rose (by more
  than a millimetre) is not carried out unasked: the click is refused, the label shows the new cost, and a second click
  approves it;
- the pointer is the game's again as soon as the mouse button and Ctrl are both up. A click you make then (a move, an
  attack, a five-foot step) is the game's, and if it orders the character anything, that order replaces the waiting
  flight order.

**Cost.** In turn-based combat (with the maneuverability pilot off; with it on, see its section below) the order costs
the route's movement plus a metre for each metre of height. It is refused
before anything happens unless the movement left covers all of it. For example, a 4 m route and a climb from 3 m to 5 m
cost 6 m: with 5 m left it is refused, with 6 m it is made. The check runs again at the click, against the movement
left at that moment.

The quote is the most the order spends on its own account, and an order that starts is finished, with the two exceptions
at the end of this list: movement spent by something else on the way, and a change of speed on the way. The route
shown and charged is measured from where the character is, also at the moment the order is sent off. The game charges
the walk as it was walked, which is not the shown length to the millimetre: on a route of one straight piece it was between 5 cm less and 1.4 cm more in tests, and a route of several
pieces costs a little more at each new start (about 8 cm more on six pieces). So the height change on arrival is settled
against what was approved at the click, not against whatever the walk left:
- the walk cost the shown route or less: the height change is charged in full, and the order costs the quote or a
  little less;
- the walk was charged more than the shown route, by up to 5 cm for each straight piece of the route, or one frame of the
  walk if that is longer (never more than the height change itself), and the walk's own movement time accounts for it:
  that excess is not charged again. The height change is made and the whole order costs exactly the quote;
- the walk was charged more than that, movement was spent on something else on the way (the walk's own movement time
  does not account for it), or the character's speed changed between the click and the arrival: nothing is settled.
  The height change is decided afresh by the ordinary rule: made at its ordinary cost if the movement left covers it,
  refused with that reason if not.

Only the walk's own movement counts as the walk; Flight's own charges during the order are kept apart. The game's own housekeeping while
the character is idle for a moment (its prediction of what a click would do) does not end an order; your Stop, Hold or
a new order does.

**Interruption.** If the move is interrupted on the way, the climb or descent on arrival is skipped and only the
movement actually walked is spent (with the pilot on, plus the turn charges of the bends already reached).

**The game's own clicks.** While Ctrl is held with a flying character selected, the game's world clicks stand aside, so
the click that flies never also issues a ground order; the confirming click is Flight's until its button comes up.
Once a click has been confirmed, that press of Ctrl stays Flight's until you let go of Ctrl: a second click made while
Ctrl is still down (a double click, or a click after the mouse has moved on) does nothing. It is not handed to the
game as a ground order, and it starts no new aim; for another aim, release Ctrl and press it again.
With the button and Ctrl both up, clicks are the game's again, also while a flight order's route is still being
checked. If such a click orders the character anything, the waiting flight order is cancelled and asks the game for
nothing more, so the new order's own route is not disturbed. Ground level is not a target: land with the Wings icon,
the panel or End.

**Hints.** The hints are lines of the altitude readout in the screen's upper left, never over the game's bars. A flying
character's line there ends "(PgUp/PgDn altitude, End land, Ctrl + mouse to aim)" for the character the gesture would
aim for. While aiming, two lines are added: how to set the height, and "Click to fly · Release Ctrl or press Esc to
cancel". While a click's route is being checked the line reads "Flight order: checking the route... · Esc to cancel"
(releasing Ctrl no longer cancels then).

**Only in ordinary play.** The gesture works in normal play and while paused, like the keys and the panel. Opening the
inventory or another full-screen window, the menu, a dialogue or a cutscene clears the preview and cancels a click that
has not been carried out yet. Ctrl held through such a window starts nothing until you press it again.

**Ctrl for other uses.** The gesture takes Ctrl only while a flying party character is selected and the pointer is
not over the interface. The game's other uses of Ctrl (key combinations, splitting a stack while dragging) work as
before. One of them changes while a flyer is in the air and selected: the game's own Ctrl click, which clicks the
ground even when a character is under the pointer, is then Flight's aim. The gesture was on Shift until the Sprint 06
review; Shift is the game's five-foot step in turn-based combat and its add-to-selection key, so the owner moved it.

## Normal play has no panel

With mouse and keyboard nothing of Flight's is fixed on screen. The controls are:
- the character's **Wings icon** to take off and land, with the cost or the refusal in its hover hint;
- **Ctrl and the mouse** to choose where to fly and how high, with the cost or the refusal in the label at the aerial
  marker;
- **PageUp, PageDown and End** as keys.

A one-line readout at the upper left shows a selected flyer's height, and Flight's messages (an order carried out, a
refusal and its reason) appear there for a few seconds.

**Wings without an icon.** A character whose Wings come without a toggle on the action bar (the mutagen's wings) takes
off with **PageUp** and lands with **End**; in the air, Ctrl and the mouse work as for anyone.

## The diagnostic flight panel (off by default)

The panel of earlier builds is still there for diagnosis. Open the mod manager (Ctrl+F10), find Kingmaker Flight, and
tick **Show the diagnostic flight panel with mouse and keyboard**. Untick it to hide the panel again. Showing or hiding it
changes no flight: a hidden panel only drops the height it was planning. The panel is not built unless this option, or
an open gamepad flight mode, first asks for it; once hidden it is inactive (its objects stay in the scene, switched
off, until Flight unloads). On a controller the panel does not need this option: it is shown while flight mode is open,
and only then (see Gamepad).

With the option on, select a party character with active Wings. A **Flight** panel appears at the left of the screen and names the character
and its Wings by the toggle's name (for Red Draconic Wings the game calls it "Wings": "Wings: can fly."). When several
characters are selected, it shows the first one that is flying, otherwise the first one with Wings.

1. **Choose a height.** On the ground, **Take off** plans a takeoff to 0.5 m, the lowest height, and nothing higher:
   the climb is its own order once the character flies. In the air,
   **Higher** and **Lower** plan one metre up or down, between 0.5 m and 9 m (from the takeoff height: 1.5 m, 2.5 m and
   so on). Choosing changes nothing in the game yet.
2. **Inspect the cost.** Under the plan, the panel says what confirming will do ("Climb to 5.0 m?") and what it costs.
   Out of combat it is free. In turn-based combat it shows the movement spent, a metre of movement for each metre of
   height (with the pilot on, two for each metre climbed, and the Fly check a climb needs), and the movement left this
   turn. If the order cannot be carried out, the panel shows why in red, for
   example "not enough movement left" or "only on this character's own turn".
3. **Confirm or cancel.** **Confirm** carries the order out. **Cancel** discards it and nothing changes. A refused order
   stays planned, so you can lower it or cancel it.
4. **Land.** In the air, **Land** lands the character. The line beside it shows what landing costs.

The panel's verdict is the order's own: confirming does exactly what the panel showed, unless the situation changed
in between (for example another effect took the character's height).

The panel is part of the game's interface layer, so a click on it is meant for the panel, not the world. Native tests
have so far driven its buttons through their own handlers; a real mouse click on it is not yet verified (see
`evidence/s04/README.md`). Move orders work as usual: a flying character
follows its normal ground path at its current height, and the game's own destination preview and movement cost apply
to that path.

## Gamepad

In the game's own gamepad mode (the game's controller setting), flight works from the controller alone. The flight
panel is flight mode's own overlay: it is on screen while flight mode is open, and at no other time.

1. **Select the flyer** with the game's own gamepad controls. No panel appears. One line near the upper left, beside
   the party portraits, says who can fly and how to open flight mode: "Valerie: Hold D-pad right for Flight", or, in the air, "Valerie flying at 3.0 m
   (Hold D-pad right for Flight)". The line is shown only when the gesture would work (ordinary play, no game window
   open).
2. **Open flight mode** by holding D-pad right for half a second. A short tap is still the game's. The flight panel
   appears for that character, with its buttons and a last line that says what each controller button does at that
   moment. While flight mode is open, Flight has the D-pad and the face buttons, and the game's own bindings for them
   stand aside. The game's triggers and its menu button stay the game's.
3. **Choose a height** with D-pad up and down. On the ground, D-pad up plans the takeoff to 0.5 m. The panel shows the
   order and its cost, or why it would be refused.
4. **Confirm** with A (Cross) or **cancel** with B (Circle). A refused order stays planned: lower it, or cancel it.
5. **Land** with Y (Triangle).
6. **Close flight mode** with B when nothing is planned. The panel disappears at once and the one line is back. Every
   button is the game's again, so you choose a destination and move with the game's own gamepad controls. A flying
   character keeps its height along the way.

Flight mode also closes by itself, and its panel and any planned height go with it, when nobody selected can fly any
more (the Wings end, the selection changes), when another selected character becomes the flyer, when a game window
or menu takes the controller (whether or not the game leaves ordinary play for it), and when Flight is disabled or
unloaded. If D-pad right is still held when the mode closes, by you or by
itself, the panel still disappears at once, and Flight keeps the game's D-pad bindings aside until you let go, so that
release is not meant to reach the game. In gamepad mode the key readout is not shown, but Flight's messages are: for
example, why a melee attack on a flyer out of reach was refused.

A character whose Wings have no icon is flown on a controller the same way: the one line names it, and flight mode
takes it off, changes its height and lands it.

## Keys

The keys reach the same controls directly, without a plan:

| Key | Effect |
|---|---|
| **PageUp** | Grounded: take off to 0.5 m. Flying: climb 1 m (from the takeoff height to 1.5 m, and so on up to 9 m). |
| **PageDown** | Descend 1 m (down to 0.5 m; landing is separate). |
| **End** | Land. |

While a selected character flies, a readout at the upper left shows its height, and a key that is refused explains why
there. In turn-based combat a key's message also says what the order spent and what is left, for example "flying at
0.5 m (1.6 ft of movement spent; 38.4 ft left this turn)." Both figures are the order's own: the cost it was charged and
the movement left as they stood when the order was decided, whatever the landing or the order then does to the
character's speed (a landing into Grease, for example). In the rare case that a landing is still finishing when the
message is written, it says what will be spent when it completes. Keys are ignored in dialogue, cutscenes, menus and while a text field or the mod manager window has the keyboard.

## The maneuverability pilot (experimental, off by default)

Open the mod manager (Ctrl+F10), find Kingmaker Flight, and tick **Maneuverability pilot (experimental)**. It can be
changed only out of combat, with everyone on the ground; otherwise the reason is shown under it. It applies to Wings in
the game's turn-based combat, on the flyer's own turn:

- A flight order's label shows its cost: turns cost 5 ft (a reversal 10 ft), climbing costs twice the height. It also
  shows any Fly check the order needs, with its chance. The check is rolled when you click; on a failure the order is not
  carried out, nothing is spent, and that maneuver cannot be tried again this turn.
- Page Up from the air is a vertical climb, which needs a Fly check: the first press shows the check and changes nothing;
  press again within 5 s to roll it. Page Down needs no check.
- A normal click-to-move while airborne is refused before the character moves (nothing is spent): fly with Ctrl and the
  mouse, where each order is priced and checked. A five-foot step (Shift) still works, and after it no other movement is
  possible this turn, as in the game. On a controller the pilot supports height and landing; horizontal flight under the
  pilot needs the mouse (land with the controller to move on foot).
- The readout shows the acting flyer's end-of-turn risk at all times, for example "Valerie · Hover · DC 15 · 40% to stay
  up · failure lands here", and the Ctrl label shows what the turn's end would need after the order.
- At the end of the flyer's turn, a flyer that did not move must make a hover check (DC 15), and one that flew half a move
  or less a slow-flight check (DC 10). On a failure it lands safely.

The rules, their sources and the evidence are in `docs/MANEUVERABILITY.md`. With the pilot off, flight is unchanged.

## Support boundary of this build

- Controllable party members only. Tested natively with one humanoid (the fixture's main character) in one open area.
- **Combat: turn-based only.** The supported combat mode is the game's native turn-based combat. A character flying
  when turn-based combat starts stays airborne. When real-time combat starts, every flying character lands, and so does
  every flyer if combat switches from turn-based to real time. In real-time combat the flight orders are refused.
- **Altitude costs movement in turn-based combat.** On the character's own turn, the panel's orders and the keys (take
  off, climb, descend, land) each spend movement, a metre of movement for each metre of height (with the maneuverability
  pilot on, two for each metre climbed from the air), from the same budget the
  character walks with. If the remaining movement does not cover the change, or it is another character's turn, the
  order is refused and nothing changes. Out of combat altitude changes are free. Automatic landings (when combat switches
  to real time, when Flight is disabled or unloaded) are never charged.
- **Ground hazards.** A character Flight holds in the air is not inside the named ground hazard (Grease) below it; after
  landing, it is. Other area effects are unchanged.
- **Reach.** Height counts toward reach as the game already measures it: a height difference up to 1.5 m counts as
  nothing, and above that as half its size. A melee attack that height alone keeps out of reach is refused at once,
  before the attacker moves, whether the flying character attacks or is attacked. When you order such an attack,
  Flight's display says why ("attack refused, target is beyond vertical reach"). Ranged attacks work as usual when range
  and sight permit. This is tested on level ground only.
- No airspace ceiling or obstacle rules yet: movement keeps the ground route's constraints.
- **Land before saving.** The game saves each character's height with the character, but Flight does not save that
  it owns that height. A save made while a character flies reloads with the character still raised, at a height
  Flight does not own: PageUp refuses to take off over it, PageDown and End have nothing of Flight's to change, and
  Flight does not clear it. Airborne save and reload is unsupported in this build: land every character before
  saving, and test with disposable saves. Area changes land every flying character first.
- **Hover stance.** A flying humanoid holds a hover stance: legs relaxed, feet trailing, clear of the floor. It is
  presentation only and changes no height, reach or cost. Qualified on one human body (see `HOVER-POSE.md`).
- **Other effects on a character's height win.** If anything else sets a flying character's height (a pit, a flight
  ability, another mod), Flight stops controlling that character and leaves the height as it is, even when the value
  is the same. End then reports "another effect holds the unit's height; flight control has ended" and changes
  nothing; "the unit's landing is still finishing" means only that Flight's own landing is still being completed.
  Flight needs its carrier-write hook for this. If the hook cannot be installed (Unity Mod Manager's log
  then shows "Carrier write hook: ..." without "inlining disabled"), takeoff and altitude keys are refused; End
  still lands a character that is already flying.

## Recovery and disabling

Pressing End lands the selected characters. Disabling the mod in Unity Mod Manager lands every flying character
first; an area transition does the same. If a landing cannot finish immediately (for example while a character is
out of the scene), the mod retries every frame until it completes.
