# Flight controls (experimental)

Kingmaker Flight 0.1.4 is an experimental prototype. A party character with active Wings can take off, hold a chosen
height while it moves along its ordinary ground route, change height and land. This also works with the
rewritten Wings in Call of the Wild (1.14.4c-2.1). Flight recognizes the 13 toggled
`BuffWings*` buffs and the mutagen's wings (`FLIGHT-SOURCE.md`). Red Draconic Wings is the one played end to end. The
mutagen's lifetime remains unqualified. In turn-based combat voluntary altitude changes cost movement. A flying
humanoid holds a hover stance (see `HOVER-POSE.md`).

## Spell flight

On a disposable profile, keep a save from before learning the spell. Enable **Spell flight (experimental)** in Unity Mod Manager while grounded. A Wizard or Sorcerer can learn the third-level [Fly spell](FLY-SPELL.md). With the verified Call of the Wild provider installed, use its Fly. Cast it on a party member and select the recipient. Click **Fly** on their action bar to take off or land. The spell has [its own speed and movement costs](FLY-SPELL.md#speed). The Wings controls and prices below describe Wings unless specified.

**Keep Flight installed for saves with standalone Fly.** Landing or disabling the option leaves the learned spell in the book. Adding Call of the Wild later does not replace it. See [saving and resuming spell flight](FLY-SPELL.md#saves-of-a-spell-flyer-stage-d) before testing.

## Experimental mouse and keyboard destinations

Enable **Experimental destination controls (mouse, keyboard and gamepad)** in the mod manager to try this scheme with one selected airborne party flyer. The option defaults to off. With it off, Ctrl + drag and the altitude keys below keep their usual behavior.

Hover empty ground to preview level flight. Click a green destination to fly. The first Ctrl + wheel detent uses the floor under the pointer at that instant. Further detents edit altitude in one-metre steps. Let go of Ctrl to keep the preview, or move the pointer more than six pixels over the world to retarget at that altitude. PageUp or PageDown starts a straight-up or straight-down preview at the flyer when there is no explicit plan. This works over the action bar. Enter confirms an explicit plan and Escape cancels it. A pending click can also be canceled with Escape. Inspect the height, price and any Fly check in the preview before confirming.

Grounded PageUp takes off to 0.5 m. Press it again to preview a climb. After a successful click, the confirmation stays visible during movement. Aim again to preview another order. Use End or the Wings icon to land. Shift steps, plain wheel zoom and tactical pause keep their existing bindings. See [Gamepad](#gamepad) for stick input. [Design and physical playtest](DESIGN-S09-DESTINATION-CONTROLS.md)

### Reading a destination

The aerial mark is the destination. The faint footprint and vertical cue tie it to the floor. During a turn the caption gives the target altitude in metres and movement in feet. **Cost** is the current quote. **Est. left** estimates the balance after travel, since the game's last walking tick can vary. A purely vertical order shows **Left**. The balance uses unrounded values, so adding the two displayed numbers can differ by a tenth of a foot. A Fly check and projected risk appear when applicable.

Green means a current allowed quote. Neutral means no change or a pending result. Red includes a refusal reason. The first wheel change uses the ground currently under the pointer. Editing height at an identical spot reuses the route, and the price is still recalculated. Editing and clicking together only previews. Confirm on a fresh press.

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
- a move with a height change is one continuous flight, in and out of combat: the character travels toward the marker
  and gains or loses height along the way, in step with the distance it has covered along the route (halfway along the
  route, halfway up), around corners too. In turn-based combat it is charged as it goes: the game charges the walk, and
  Flight the rest of the order's cost as it is earned, so a flight stopped halfway costs about half;
- a move at the character's own height is level travel, and pointing at the character's own spot changes only the
  height.

A route with corners is flown one straight piece at a time, in and out of combat.

If the flight is stopped, replaced by another order or interrupted, the character keeps the height it has reached:
nothing more of the climb or descent is made afterwards. Pausing the game only halts the flight: nothing moves or changes
height while paused, and unpaused the flight goes on to its point and height. A height key (or the panel) during the
flight is the newer instruction about height: the flight stops changing height there and goes on level to its point.
Holding the Wings icon keeps the current height while the character travels forward. Releasing off the icon resumes the climb or descent from the height held. With the pilot on, a routine ascent resumes at up to 45 degrees. With the pilot off, the limit is 2 m vertically per metre forward, or the order's original slope if steeper. A late release can leave the flyer below or above the marker at the point. The arrival message gives the height reached. A click on the icon can land the flyer.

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

**Changing height on the way.** A height key or panel command takes over from the flight's planned climb or descent. The old height marker disappears. The command's message shows the height and movement spent, or the reason it was refused. The native move can continue to the point at the new height.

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

Flight counts horizontal travel and the height gained or lost separately. For example, suppose a flight is quoted at 12 m for 8 m forward and 4 m up. With the pilot off, if you hold Wings for part of the route and Stop after 7 m forward and 2 m up, the cost is 9 m. Any pilot bend fees apply at the bends the character reaches.

The game charges its own walk as it goes. At arrival Flight settles any confirmed travel left unpaid. If the walk charged more than its route, Flight can absorb the difference from the extra still due for height. A shallow pilot descent has no height extra, so a small walk overrun can remain in the recorded cost. After a change of speed, the remaining height charge follows the proportion of height made. Other uses of the turn's movement keep their own charges.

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
off, until Flight unloads). Gamepad Flight mode uses the panel for takeoff and original controls. Experimental airborne destinations use a compact readout (see Gamepad).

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

### Experimental gamepad destinations

Enable **Experimental destination controls (mouse, keyboard and gamepad)** in the mod manager. This setting and the maneuverability pilot are separate and both default to off. Select **one unlinked flyer** with active Wings. Kingmaker can keep a party linked during exploration even when a single portrait is highlighted. Unlink the flyer using the game's party controls first.

Hold D-pad right for half a second to open Flight. On the ground use D-pad up and A / Cross to take off to 0.5 m. In the air a compact readout replaces the height panel. Release the sticks and buttons before aiming.

| Control | While airborne in Flight |
|---|---|
| Left stick | Aim at bare floor. Release to hold the proposed point. The first aim starts below the flyer. A later aim starts from the existing mark. |
| D-pad up or down | Edit the target height in one-metre steps, within the usual limits. Without a chosen point the mark starts directly above the flyer. |
| Right stick | Move the camera. An existing mark stays at its world position. |
| A / Cross | With the left stick at rest, confirm the previously displayed green quote. Editing and confirming together only updates the preview. Check the new quote and press again. |
| B / Circle | Cancel the preview or waiting route for free. Press again to close. If the left stick is still deflected, the closing prompt stays up until you release it. No third press is needed. |
| Y / Triangle | Land at the displayed price, including during a climb or descent. If the price changes, check it again before pressing Y. A landing request cancels any order still waiting for a route, even when landing is refused. During a combined flight, a refused request stops the height change and lets the walk continue. A turn fee earned on that step still counts. |

The vertical cue links the ground footprint to the aerial endpoint. A small cross means the stick is off the floor. Height edits still count. Move back onto floor to see the updated destination or cancel with B / Circle. Stop or a new command clears the edit. The fly prompt appears only when the displayed order is ready to confirm. Neutral means no order is ready. Red explains the refusal. The route line appears only in turn-based combat. A pending move still owns its route. Canceling a preview leaves an executing order alone. Close Flight for the game's normal actions, movement controls, attacks and interactions.

A new selection, turn, device or input context discards the old plan. Losing the active Wings also ends the plan. If a window interrupts the hold that opened Flight, Flight keeps the release. A short tap without the hold stays with the game.

In turn-based play a selected five-foot step reserves horizontal movement for the step. Switch step mode off before confirming ordinary travel. After taking a step, wait until your next turn to fly horizontally. A landing remains available if you can pay for it.

[Candidate 3 landing tests](evidence/s09b/CANDIDATE-3.md) · [Candidate 2 measurements and physical checks](evidence/s09b/CANDIDATE-2.md) · [Original gamepad qualification](evidence/s09b/DESKTOP.md)

### Original gamepad controls

With destination controls off, or when the selection does not qualify for a single destination, the original height panel remains available.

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

With experimental destinations disabled, keys reach the controls directly.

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

- A flight order's label shows its cost: turns cost 5 ft (a reversal 10 ft); a climb along a route costs the route plus
  the climb, or twice the climb when it is steeper than 45° (a climb straight up costs twice its height); a descent costs
  its route or its drop, whichever is more. It also
  shows any Fly check the order needs, with its chance. The check is rolled when you click; on a failure the order is not
  carried out, nothing is spent, and that maneuver cannot be tried again this turn.
- An airborne vertical climb needs a Fly check. The original Page Up key shows the check first and requires another press within five seconds. With experimental destinations enabled, confirm the shown price and risk with Enter, a click or A / Cross as appropriate.
- Native unpriced movement remains restricted. Use an approved flight order. With experimental destinations enabled, both mouse and gamepad can aim and confirm priced horizontal travel. With the option off, use Ctrl and the mouse for pilot horizontal orders. The original gamepad scheme can change height and land. The native five-foot step still works and prevents further flight movement that turn.
- The readout shows the acting flyer's end-of-turn risk at all times, for example "Valerie · Hover · DC 15 · 40% to stay
  up · failure lands here", and the Ctrl label shows what the turn's end would need after the order.
- At the end of the flyer's turn, a flyer that did not move must make a hover check (DC 15), and one that flew half a move
  or less a slow-flight check (DC 10). On a failure it lands safely.

The rules, their sources and the evidence are in `docs/MANEUVERABILITY.md`. With the pilot off, flight is unchanged.

## Choosing a height indoors

A low hover puts your feet 0.5 m above the game's floor contact. Your head and shoulders must fit too. Flight checks the whole body on the walking route, including corners and the approach to each opening. The same checks apply with either control scheme. They cannot open a locked door or switch you to the floor above.

- **Irovetti's palace.** Try the long red carpet beside the fountains. The measured middle of that strip has room for a 2.5 m hover on the tested human. Stay near the centre. Its edges, side rooms and the separate short carpet patch south of the atrium statue have different boundaries. Only the western portion of that short patch is approved for a high hover. The western double door must be accessible in the game.
- **Jamandi’s throne room.** On the central red carpet the two measured bays on opposite sides of a chandelier have room to climb. A 5.5 m hover fits the tested human in the bays and is too high to cross under the light. Descend to 0.5 m before crossing. These are small patches. Walkable floor by itself does not establish headroom.
- **Vordakai's Tomb, level one.** The narrow strip through the middle of the open stone arch has room to rise on the two flat approaches. The projecting stone makes the central opening lower. Descend first. The raised threshold can lift the model briefly by about 10 cm. The level two overhang has no high grant. Avoid using the unprotected base game mod build here.
- **Capital tavern and Old Sycamore.** Try a low hover in clear space. Land before the tavern stairs. A different floor above you cannot supply the room for a climb.
- **Outside.** The usual 9 m maximum remains available on open ground with verified support. A platform, such as the Stag Lord watchtower, can still block your route.

Green applies to the displayed order. Wait for a route if the preview is neutral. If it turns red, read the reason. **Too high for the archway** means the route passes through a lower opening. **Too high for this room** means the body cannot fit at that height. In **unverified** interiors only the first 3 m above the floor are considered for the whole body. **Clearance** can also fail because of a physical obstacle. If Flight cannot verify the floor, return to a known clear patch before trying again.

To cross a low opening, order a descent where you are, then order level travel. Climb again after arriving. With destinations on, clear any edited plan with Escape. Use PageDown and Enter, click the lower green destination, then use PageUp and Enter. On a gamepad, cancel the red mark with B / Circle, set a lower height with the D-pad and confirm with A / Cross. With both options off, the altitude keys act directly. Flight never ducks or lands automatically to make an order fit. Use the Wings icon or End for a deliberate landing, and land before saving.

[Measured places and limitations](evidence/s11/AIRSPACE.md) · [Original return-walk misses](evidence/s11/RUNTIME.md) · [Current passage results](evidence/s11/FINAL.md) · [Practice](evidence/s11/PLAYTEST.md)

## Support boundary of this build

- Controllable party members only. These routes were tested natively with the fixture's humanoid flyer. A second body size was checked offline.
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
- Flight follows the ground route and checks the supporting floor, native placement and body clearance.
  Unverified indoor space has a provisional 3 m limit to the **top of the body**. Try a low hover.
  A missing floor or blocked descent can prevent voluntary landing. Return to a verified clear patch
  and try again. These checks do not establish safe passage throughout the campaign.
- **Land before saving in a valued campaign.** The [Sprint 12 experiment](evidence/s12/CANDIDATE-2.md)
  covers disposable exploration saves with an active Red Draconic Wings source on verified ground.
  Stop on a clear patch. Keep a separate good grounded save. If Flight declines a save, finish moving,
  land everyone and try a new slot. Wait for landing to finish even after disabling Flight.
  An area change can still finish when Flight declines its autosave. If that happens, stop and
  save on clear ground once the next area is ready. Keep your earlier backup.
- In the tested room, a stable flyer stays aloft during a save and resumes at the same height after a
  restart. For Wings, all three experimental options can stay off. Check the lit Wings slot and height before moving.
  PageDown lowers by one metre. Click Wings to land. An actual area change still ends flight.
- Loading the tested Wings-only save without Flight leaves the character on its supporting floor. Keep any other
  required mods in place. Walk and save again on the ground. Reinstalling Flight and loading that new
  save leaves the character grounded. A missing or unverifiable source cannot start a new flight.
  There is no repair for older saves made with an unowned height.
  Use the [guarded practice](evidence/s12/PLAYTEST.md) to try this in isolation.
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
