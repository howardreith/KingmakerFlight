# Flight controls (experimental)

Kingmaker Flight 0.1.6 is an experimental prototype. A party character with active Wings can take off, hold a chosen
height while it moves along its ordinary ground route, change height and land. This also works with the
rewritten Wings in Call of the Wild (1.14.4c-2.1). Flight recognizes the 13 toggled
`BuffWings*` buffs and the mutagen's wings (`FLIGHT-SOURCE.md`). Red Draconic Wings is the one played end to end. The
mutagen's lifetime remains unqualified. In turn-based combat voluntary altitude changes cost movement. A flying
humanoid holds a hover stance (see `HOVER-POSE.md`).

## Which build this page describes

- **Installed release and source on main: 0.1.6** (release merge `9b5cb3c`, tag `v0.1.6`). Everything below is 0.1.6 unless it is
  marked *unreleased candidate*.
- **The unreleased candidate** (branch `claude/flight-final`, stacked on the draft pull requests #48 to #57, none merged or
  released; version still 0.1.6). It adds, with no new setting and the same defaults (all three experimental options off):
  - *turn-based combat, Sprint 19*: a flyer whose move action is spent is refused before it moves, or stopped on the way, when an
    attack or spell would need the standard action's movement to reach; the standard action is kept and the message says what it
    needs; an approach that ends short names why; repeated identical floor notices are shown once;
  - *leaving an area, Sprint 20*: flyers really reach 0.5 m while converging on the exit (0.1.6 only approached it); the combat log
    names the movement charged for a low-passage descent or landing in turn-based combat;
  - *Sprint 21*: a climb or descent you ordered is no longer cancelled by the game's empty AI interruptions; the player's Stop and a
    cutscene's control lock still end it;
  - *Sprint 22*: party members ordered together on uneven ground reach the ordered height instead of stopping just short;
  - *Sprint 26*: Glitterdust aimed below a high flyer leaves a Flight-held body outside its 10 ft spread untouched, in its preview
    and its cast;
  - *with **Spell flight** on, Sprints 24 and 25*: [Mass Fly](FLY-SPELL.md#mass-fly-sprint-24) and
    [Overland Flight](FLY-SPELL.md#overland-flight-sprint-25).
  - Not player-visible: Sprint 23's falling damage exists only in the lab (no setting, save or menu reaches it); Sprints 27 and 28
    are research and a lab-only enemy pilot (no unit gets an AI controller).
  The candidate's playtest guide, its qualification and its known failures are in [PLAYTEST-CANDIDATE.md](PLAYTEST-CANDIDATE.md).

## Spell flight

On a disposable profile, keep a save from before learning the spell. Enable **Spell flight (experimental)** in Unity Mod Manager while grounded. A Wizard or Sorcerer can learn the third-level [Fly spell](FLY-SPELL.md), the fifth-level [Overland Flight](FLY-SPELL.md#overland-flight-sprint-25) on themselves (Sprint 25, unreleased), and (Sprint 24, unreleased) the seventh-level [Mass Fly](FLY-SPELL.md#mass-fly-sprint-24), whose every recipient then has its own **Fly** command. With the verified Call of the Wild provider installed, use its Fly, Overland Flight and Mass Fly. Cast Fly on a party member (touch), Overland Flight on the caster only, and Mass Fly on a point near the party. Select each recipient and click **Fly** on their action bar to take off or land. The spell has [its own speed and movement costs](FLY-SPELL.md#speed). The Wings controls and prices below describe Wings unless specified.

**Keep Flight installed for saves with standalone Fly.** Landing or disabling the option leaves the learned spell in the book. Adding Call of the Wild later does not replace it. See [saving and resuming spell flight](FLY-SPELL.md#saves-of-a-spell-flyer-stage-d) before testing.

## Direct flight in Sprint 15

**Experimental playtest.** Version 0.1.5 changes how you aim. Hold Ctrl and move the mouse vertically to set height. The wheel stays available for zoom. The 0.1.4 game tests predate these changes. Start in an isolated practice session with all three experimental options off.

| Gesture | Expected action |
|---|---|
| PageUp on a grounded character with an active source | Rise smoothly to 0.5 m. |
| Click the floor while flying | Travel at the present height over the supporting surface. Click elsewhere to redirect. |
| Drag a selection box | Kingmaker owns the press, rectangle and selection. Flight acts only on a resolved movement click. |
| Hold Ctrl over a floor point | Keep that point fixed. Move the mouse up or down to adjust the target height, with no button held. |
| Release Ctrl | Keep the edit. Move more than six pixels over the world to change the destination while retaining the height. Hold Ctrl again to refine it. |
| Click during or after the edit | Submit one order. Release Ctrl before another order. |
| Escape | Discard the edit or cancel a pending single click. A previous accepted course continues. Use the game's Stop command to interrupt travel. |
| End or the active source icon | Pay for descent and land in place. The source remains available while active. |

Keep using normal camera zoom, portrait selection and Shift steps. The wheel never edits altitude. Menus, ability targeting and non-movement actions belong to Kingmaker, except that since 0.1.6 a point teleport aimed for a flying caster takes its arrival height from Ctrl and the mouse (see Teleports below). Return to ordinary play and release an already held Ctrl before starting another edit.

## Sprint 16 playtest changes

New in 0.1.6 (Sprints 16 to 18).

- **One click for a shown order.** A level click on a turn-based destination you can see priced flies on that click, even if the pointer wobbles by a few pixels or the camera settles. After an arrival a still pointer previews again, so the next click is priced before you make it. A real change of price, risk or route still asks for one more click. With the original controls (destination controls off) and the pilot on, a turn-based click is Flight's priced order and flies on that one click too; with both off it is the game's own move.
- **Failed maneuvers explain themselves.** After a failed sharp turn or steep climb the refusal names what still flies (within 45° of your heading, height in place, landing) and says the restriction ends next turn. Nothing is spent on a failed order.
- **Combat log.** Every pilot roll appears once in Kingmaker's scrollable combat log, for example "Leinna · sharp turn 154° · Fly 5 + 9 = 14 vs DC 15 · failed. No movement spent. Another sharp turn is unavailable until next turn." Hover over the entry for the Fly modifier's parts (Dexterity, armor check, size, maneuverability, spell bonus). The Fly check is untrained: Flight does not add Mobility ranks.
- **The game's own destination marker.** An accepted flight order shows Kingmaker's four-part green destination indicator at the aerial endpoint while the flyer travels. It fades in like the game's marker and disappears on arrival, Stop or a new order. The height guide is unchanged while you aim.
- **Low doorways.** Flight plans the whole course as one order with one price. A flyer descends before a low opening, passes it low and climbs back toward the height you asked for once the room allows it. If the opening is too close to glide down to, the flyer descends where it is first. If even the lowest hover does not fit, it flies to the near side, lands and walks through on the game's own route, then stays on the ground; with no room before the opening it lands where it is. The price includes every descent, climb, landing and walk; the combat log says what happened. Stop or a new order ends the course where it is; a new order given while the flyer is still airborne replaces it (during the walk the character is on the ground, and a click is the game's own move). After a dip the course climbs back as high as the passage allows, which can be a little under the height you asked for (a flyer at the indoor limit crossing a sill or ramp): it crosses in one order without landing, and one press of Page Up afterwards puts it back at the limit.
- **Clicks, attacks and the party at low openings.** The game's own moves get the same help: a default-controls click, an approach to attack or cast (Acid Splash on an enemy beyond a low doorway, for example), and party members following a formation. Such a move pauses while the flyer descends, or lands where it cannot hover, and then goes on. The descent or landing costs what a height key would, and the combat log names it with that cost in turn-based combat (for example "descends to 1.25 m to pass the low passage (1.3 ft of movement for the descent)"); the walk itself is charged by the game as usual. A second, lower opening on the same move lowers the flyer again. Unlike a planned course, such a move does not climb back afterwards: the flyer stays at the lower height until you raise it or give a flight order. A scripted or AI move is not adapted and stops at the opening as before.
- **A click beside a moving flyer.** Clicking next to a flyer that is still travelling makes a short move there, as a walker stops where you click (it no longer reads as "straight up or down").
- **Usable indoor heights only.** Dragging the height up indoors stops at the highest height that fits this flyer here, labelled quietly, for example "1.18 m · indoor limit" or "· overhead" under a beam or chandelier. Reversing off the limit responds at once. Page Up, the controller and formation members use the same limit, the same one the route check uses.
- **Teleports.** Dimension Door, its party form and (with Call of the Wild, which adds it) the Teleportation school's Shift keep a flyer at its height above the destination floor, including a floor higher or lower than where it started, within that floor's headroom. While you aim one of them for a flying caster, the arrival height is chosen as a destination's is: hold Ctrl over the floor point to pin it, move the mouse up or down for the height (the same green height guide and the game's indicator show the point), and click to cast there; the cast goes to the pinned floor point, not wherever the pointer has moved. Releasing Ctrl keeps the height and the pin until you move the pointer more than six pixels. The wheel stays the camera's, and there is no controller equivalent in this release (the game's controller targeting keeps its buttons). The chosen point stays within the spell's range counted in three dimensions. Escape leaves the targeting and the chosen height. Other ways of moving a character (scripted moves, cutscenes) are the game's own.
- **Real-time combat with pause.** Flyers stay airborne when combat starts in either mode and when you switch modes. In real time, orders take game time and no turn movement: an order pays its turn-based price in time, so 2 m forward and 4 m up takes as long as 8 m of travel, not as long as a 2 m walk. With the pilot on, each flyer's flight is judged once per 6 s round of game time (hover DC 15 or slow flight DC 10), and sharp turns and steep climbs are checked as in turn-based combat: a new order that turns a flyer already moving is judged from its current heading (a reversal given as a new order is a reversal), while a flyer hovering still turns freely. A maneuver you failed, with any control, stays unavailable until the flyer has completed a round of combat time (its next turn-based turn ending, or a 6 s real-time round, which pause does not run); switching modes does not reset it, and a real-time refusal says so. When an idle flyer has a target, the game's party AI may attack with it, as it does with a walker.
- **Hits to physical wings.** With the pilot on, a flyer held up by Wings that takes damage makes one DC 10 Fly check per damaging hit. A failure drops it 10 ft, or lands it safely when that would go below 0.5 m. Magical Fly is exempt.
- **Leaving an area.** As soon as the party heads for an exit, flyers descend toward 0.5 m on the way (or land where they cannot hover lower; in 0.1.6 the descent only approaches 0.5 m, and the *unreleased candidate* reaches it, Sprint 20); once everyone has gathered, the exit waits for descents still under way, at most six seconds of game time, so a pause never runs it out. Each flyer keeps walking toward the exit while it descends. Pauses never run out a descent or landing for a low opening or a teleport's arrival either.
- **Formation members.** Party members ordered as a formation show the game's green indicator at their own aerial endpoints, and follow a planned course through low openings like the leader.

## Experimental mouse and keyboard destinations

**Experimental destination controls (mouse, keyboard and gamepad)** defaults to off. Both mouse settings use the same Ctrl gesture. With it off a safe level click keeps native movement, and PageUp and PageDown issue direct orders. With it on a single airborne character previews level travel over the floor. PageUp or PageDown starts a height preview at the flyer, including over the action bar. The straight climb follows the flyer until you deliberately move the pointer to choose a destination. A Ctrl edit stays at its floor point even if the earlier order takes you away from it. A further Page key press adjusts the current plan. Hold a Page key for 0.1 m changes after the first metre. Click to submit it. Enter can confirm an explicit plan with a displayed legal quote. See [Gamepad](#gamepad) for stick input.

### Reading a destination

The aerial ring marks the endpoint. A thin green line shows height over the footprint. The ring stays neutral until the route is checked. A red line and reason indicate refusal. In exploration the cursor does not request paths. A click starts validation. In turn-based combat let the pointer settle for about 150 ms to see a price. A quick click can start that calculation immediately. The current flight keeps moving while you aim. A level click uses the height at handoff. The price may fall as you move. A higher price or changed risk requires another confirmation. This also applies to a priced redirect with destination controls off. When you confirm and the price has risen, that flyer can hold a climb, descent or walk for up to 1.5 seconds while you read the new offer. Confirm again to recheck the route, cost and risk. The same rule applies to an ordinary click from rest followed by a Ctrl redirect. Escape or B / Circle dismisses the offer. If you wait too long or the route check times out, the previous legal course continues. Check the new price before trying again. Stop ends the old order. Read movement in feet, height in metres, and the Fly check and projected risk where applicable. The estimated balance allows for variation in the final walking tick.

## The Wings icon

The quickest way to fly is the character's own **Wings** ability on the action bar. The game places it there when the
character gains Wings.

- **Take off.** Click the icon while the character is on the ground: it takes off to 0.5 m, the lowest height Flight
  holds. Climb from there with the mouse (hold Ctrl) or the keys.
  - If the Wings are switched off, the same click switches them on and takes off. One click is enough, and the
    ability's own requirements still apply. Stop or a replacement walk before launch cancels the pending request. A toggle already on before the click stays on.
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

1. Select one airborne party member. Point to clear floor a few steps ahead and hold **Ctrl**.
2. Without pressing a button move vertically. At 1080 lines there is a five-pixel dead zone followed by 60 pixels per metre. Hold at the top or bottom edge for continued adjustment. The normal range is 0.5 to 9 m. A known ceiling may lower the limit. Full clearance and route checks still apply.
3. Try **1.37 m**, release Ctrl, move to a new point and click. Aim again during travel for **2.65 m**, then reverse before arrival. A plain redirect uses the altitude reached at handoff. A refusal should leave a valid course intact.
4. Aim directly over the same footprint on the same floor for **4.20 m**. Stop halfway through the climb. Check the height, then land. Below the minimum hover a landing finishes touchdown.
5. In exploration add a second flyer and a walker. The cursor anchors the native formation. Right-drag to turn a level formation. A level move keeps each flyer's own altitude. A Ctrl edit gives both flyers the same height over their own floors. The walker keeps its ground slot. A blocked member needs its own safe destination. In combat command only the acting character.

A new selection or mode clears an edit. Escape cancels a preview. A held source icon can pause the active order's height until release. Dragging off the icon resumes it. A new legal order starts from the actual position and balance. The game charges horizontal movement. Flight settles height earned to date and does not refund movement already made.

### Turn-based prices

H is the horizontal route length in metres. V is the absolute change in altitude. Use D = V for Wings and D = V / 2 for the Fly spell. Maneuver checks and applicable turn fees are separate.

| Action | Pilot off | Pilot on |
|---|---|---|
| Level travel | H | H |
| Rise from flight | H + 2V | max(H, V) + V |
| Descend or land | H + D | max(H, D) |
| Take off to minimum hover | 0.5 m | 0.5 m |

The first 0.5 m of a takeoff costs 0.5 m. A single order from the ground to 1.5 m costs 2.5 m, including the climb above minimum hover. Rising from 1.25 to 3.50 m costs 4.50 m. Stopping after a gain of 0.80 m earns 1.60 m. Landing from 4 m costs 4 m with Wings or 2 m with Fly. A 4 m route climbing 2 m costs 8 m with the pilot off and 6 m with it on before turns. A rise steeper than the horizontal distance can require a pilot check. Out of combat these actions still take game time and spend no turn movement.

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
| Left stick | Aim at bare floor. Release to hold the proposed point. Let the stick settle for about 150 ms even while travelling. The first aim starts below the flyer. A later aim starts from the existing mark. |
| D-pad up or down | Tap for a metre or hold for 0.1 m adjustments after the first metre, within the usual limits. Without a chosen point the mark follows the flyer. A mark chosen with the stick stays at its floor point. |
| Right stick | Move the camera. An existing mark stays at its world position. |
| A / Cross | With the left stick at rest, confirm the previously displayed green quote. Editing and confirming together only updates the preview. Check the new quote and press again. |
| B / Circle | Cancel the preview or waiting route for free. Press again to close. If the left stick is still deflected, the closing prompt stays up until you release it. No third press is needed. |
| Y / Triangle | Land at the displayed price, including during a climb or descent. If the price changes, check it again before pressing Y. Only an accepted landing retires the previous course. A refusal leaves a legal order running. A turn fee earned on that step still counts. |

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

Page keys adjust a fractional height by one metre within the legal range. From 1.37 m, PageUp aims for 2.37 m. With a mixed party selected, height keys act on flyers. Select a walker separately to take off. The readout identifies a pending movement or a refusal. After a paid key order ends or stops, it shows earned movement and the balance on the original turn. A newer message keeps priority. Keys yield to dialogue, cutscenes, menus and text entry.

## The maneuverability pilot (experimental, off by default)

Open the mod manager (Ctrl+F10), find Kingmaker Flight, and tick **Maneuverability pilot (experimental)**. It can be
changed only out of combat, with everyone on the ground; otherwise the reason is shown under it. It applies to Wings in
the game's turn-based combat, on the flyer's own turn:

- A flight order's label shows its cost: turns cost 5 ft (a reversal 10 ft); a climb along a route costs the route plus
  the climb, or twice the climb when it is steeper than 45° (a climb straight up costs twice its height); a descent costs
  its route or its drop, whichever is more. It also
  shows any Fly check the order needs, with its chance. The check is rolled when you click; on a failure the order is not
  carried out, nothing is spent, and that maneuver cannot be tried again this turn.
- An airborne vertical climb needs a Fly check, in real-time combat as well as on the flyer's turn, whichever control asks for it: Page Up, the flight panel, the controller or an aimed order. The original Page Up key shows the check first and requires another press within five seconds; with several flyers selected, each gets its own offer and the next press confirms each one's own check. Nothing is rolled or changed by the first press, and an earlier order keeps flying meanwhile. An offer lapses when the combat mode, the turn, the flight or its source changes or another order is given. With experimental destinations enabled, confirm the shown price and risk with Enter, a click or A / Cross as appropriate.
- The pilot requires priced movement on the acting turn. A plain level click can open a quote. Check the terms before confirming. The original gamepad scheme supports height and landing. The native five-foot step still prevents further flight movement that turn.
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

In turn-based combat a level order can be charged a little more than its quote on arrival (up to about 15 cm on Wings and 30 cm on the Fly spell): the game counts the frame it takes to stop. An order that also climbs pays that frame out of its climb charge as far as the climb charge still left covers it; a very small climb can leave a little over its quote, which Flight records.

A green ring means the displayed quote passed its checks. The green height line by itself says nothing about clearance. Click a neutral exploration destination to check the route. If it turns red, read the reason. **Too high for the archway** means the route passes through a lower opening. **Too high for this room** means the body cannot fit at that height. In **unverified** interiors only the first 3 m above the floor are considered for the whole body. **Clearance** can also fail because of a physical obstacle. If Flight cannot verify the floor, return to a known clear patch before trying again.

Since 0.1.6 a level order through a low opening descends before it on its own, passes it low and climbs back toward the requested height where the room allows; an opening too low to hover is crossed by landing on the near side (or in place) and walking through (see [Sprint 16 playtest changes](#sprint-16-playtest-changes)). After landing to walk, the flyer stays on the ground. Use the Wings icon or End for a deliberate landing, and land before saving.

[Measured places and limitations](evidence/s11/AIRSPACE.md) · [Original return-walk misses](evidence/s11/RUNTIME.md) · [Current passage results](evidence/s11/FINAL.md) · [Practice](evidence/s11/PLAYTEST.md)

## Support boundary of this build

- Controllable party members only. Native checks are per build: 0.1.6's are in `evidence/s16` to `evidence/s18`; the unreleased
  candidate's in `evidence/s19` to `evidence/s28` and [PLAYTEST-CANDIDATE.md](PLAYTEST-CANDIDATE.md).
- **Combat: turn-based and, since 0.1.6, real time with pause.** A character flying when combat starts
  stays airborne in either mode, and switching modes keeps it airborne. In real time, flight orders and height changes
  take game time and no turn movement, paying their turn-based price in elapsed time; the maneuverability pilot judges
  each order's maneuvers and each flyer once per 6 s round. (0.1.5 and earlier land every flyer in real-time combat.)
- **Altitude costs movement in turn-based combat.** See [turn-based prices](#turn-based-prices). Voluntary orders use the acting character's movement budget. A refusal spends nothing. Automatic safety landings have no fee.
- **Ground hazards.** A character Flight holds in the air is not inside the named ground hazard (Grease) below it; after
  landing, it is. On the *unreleased candidate* (Sprint 26) Glitterdust also leaves a Flight-held body outside its 10 ft spread
  untouched, in its preview and its cast. Other area effects are unchanged.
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

### When something looks stuck

1. Use the game's Stop on the character. It ends a flight order, a planned course (its flight, its landing and its walk)
   and a native move Flight was holding for a low passage. A landing below the minimum hover still touches down; nothing
   of the course follows it.
2. Press End to land the selected characters.
3. If a character still does not respond, disable Flight in Unity Mod Manager, wait until every flyer has landed, then
   enable it again. Disabling ends every order, course, held move, exit gather and teleport height pin. It gives a
   real-time order's speed back to the game and clears queued wing-hit landings and the lockout a failed maneuver carries
   across a switch of combat mode. A maneuver that failed in the current turn stays failed for that turn: disabling and
   enabling again does not give it a new roll.
4. Save only at rest, on clear ground. Flight refuses a save whenever a flyer **it holds** is not safely settled, and says
   why ("Stop on clear ground and land before saving"): climbing, travelling, descending or landing, an unfinished order, a
   landing that could not complete where it is, uncertain support or ownership, a missing or expired flight source, or a
   pending release or placement, so a stationary flyer can be refused too. During a fight the game itself does not allow
   saving. The refused save writes nothing and the earlier slot stays. With nobody held in the air, a character walking on
   the ground is the game's: a ground walk (including the walk through a low passage after its landing) saves as an ordinary
   grounded character; if another member is still held in the air, that flyer decides. A save made at rest, hovering, loads at the saved height over the same floor only when its flight source is
   still there and valid and the placement checks pass on load; otherwise the character loads grounded, as the game placed
   it (lab cells `s17-save-*`: after a passage ending between steps, a teleport to another floor and a real-time fight).
5. Never remove Flight from a campaign whose characters learned the standalone Fly spell ([FLY-SPELL](FLY-SPELL.md)).

*Unreleased candidate (Sprint 19).* An attack or spell a flying character was ordered to approach for can end at the edge of reach without being used. When
that happens Flight says why: the target was out of range or out of sight when the approach ended, or no action was left
(for example "Acid Splash was not used: the target was out of range when the approach ended."); the game itself says
nothing. It adds "Click the target again" only when the character still has the action and, for a target out of range, the
movement left covers the travel to it. In
turn-based combat the game aims its approach where the target stood when you clicked, so a target that moves away
meanwhile is not followed, for a walking character too (lab cell `s19-combat-open`); a second click with the action and
movement left approaches it where it now is. In real time the lab's approaches followed a target that moved 1 m away
and cast.

*Unreleased candidate (Sprint 19).* In turn-based combat, once a flying character's move action is spent the game would let an approach use the standard action's
movement and then leave nothing to cast or attack with. Flight refuses such an order before the character moves, or stops it
on the way if its path proves longer than the straight line, and says what it needs ("Acid Splash was not used: not enough
movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)"). The standard action
is kept: a target already in range can still be attacked or cast at on that turn. An approach the move action can afford
runs as before. A walking character is left to the game, which spends the action on the approach.

*Unreleased candidate (Sprint 21).* A takeoff or height change you ordered keeps going when, in real-time combat, the party AI gives the character an attack
of its own; your own commands and the game's Stop still end it. A takeoff stopped before the lowest hover lands the
character, and the message says so ("the takeoff stopped below the lowest hover; landed").

Lab cells: `s17-lifecycle` covers Stop-style events against a planned course in game. Disabling and enabling during a
course's walk is its `lifecycle disable` cell. `s17-disable-open` disables while hovering, during a flight order and
during a paced real-time order, and while a teleport arrival height is pinned (the flyer lands, no pin is left, and a
cast after enabling again arrives at the flyer's height then). The maneuver lockout has no cell.
