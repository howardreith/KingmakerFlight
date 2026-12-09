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

- **Take off.** Click the icon while the character is on the ground: it takes off to 3 m.
  - If the Wings are switched off, the same click switches them on and takes off. One click is enough, and the
    ability's own requirements still apply.
- **Land.** Click it again in the air to land, at the landing's cost. The Wings stay on.
- **Lit icon.** The icon is lit only while the character is flying. Visible wings on the ground do not light it.
- **Hover hint.** Hovering the icon shows what the next click does and what it costs, or why it would be refused.
  For example: "Click to take off to 3.0 m. Costs 9.8 ft of movement; 40 ft left this turn." The game's own Wings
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
The icon, the panel, the keys and the controller all use the same orders, costs and refusals.

## The flight panel

Select a party character with active Wings. A **Flight** panel appears at the left of the screen and names the character
and its Wings by the toggle's name (for Red Draconic Wings the game calls it "Wings": "Wings: can fly."). When several
characters are selected, it shows the first one that is flying, otherwise the first one with Wings.

1. **Choose a height.** On the ground, **Take off** plans a takeoff to 3 m. In the air, **Higher** and **Lower** plan
   one metre up or down, between 0.5 m and 9 m. Choosing changes nothing in the game yet.
2. **Inspect the cost.** Under the plan, the panel says what confirming will do ("Climb to 5.0 m?") and what it costs.
   Out of combat it is free. In turn-based combat it shows the movement spent, a metre of movement for each metre of
   height, and the movement left this turn. If the order cannot be carried out, the panel shows why in red, for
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

In the game's own gamepad mode (the game's controller setting), the flight panel works from the controller alone.

1. **Select the flyer** with the game's own gamepad controls. The panel appears with the hint "Hold D-pad right: flight
   controls".
2. **Open flight mode** by holding D-pad right for half a second. A short tap is still the game's. While flight mode is
   open, Flight has the D-pad and the face buttons, and the game's own bindings for them stand aside. The game's
   triggers and its menu button stay the game's.
3. **Choose a height** with D-pad up and down. The panel shows the order and its cost, or why it would be refused.
4. **Confirm** with A (Cross) or **cancel** with B (Circle). A refused order stays planned: lower it, or cancel it.
5. **Land** with Y (Triangle).
6. **Close flight mode** with B when nothing is planned. Every button is the
   game's again, so you choose a destination and move with the game's own gamepad controls. A flying character keeps
   its height along the way.

The panel's last line always says what each button does at that moment.

Flight mode also closes by itself when the panel goes away, when the panel shows another character, and when Flight is
disabled or unloaded. If D-pad right is still held then, Flight keeps the game's D-pad bindings aside until you let
go, so that release is not meant to reach the game. In gamepad mode the key readout is not shown, but Flight's messages are: for
example, why a melee attack on a flyer out of reach was refused.

## Keys

The keys reach the same controls directly, without a plan:

| Key | Effect |
|---|---|
| **PageUp** | Grounded: take off to 3 m. Flying: climb 1 m (up to 9 m). |
| **PageDown** | Descend 1 m (down to 0.5 m; landing is separate). |
| **End** | Land. |

While a selected character flies, a readout at the upper left shows its height, and a key that is refused explains why
there. Keys are ignored in dialogue, cutscenes, menus and while a text field or the mod manager window has the keyboard.

## Support boundary of this build

- Controllable party members only. Tested natively with one humanoid (the fixture's main character) in one open area.
- **Combat: turn-based only.** The supported combat mode is the game's native turn-based combat. A character flying
  when turn-based combat starts stays airborne. When real-time combat starts, every flying character lands, and so does
  every flyer if combat switches from turn-based to real time. In real-time combat the flight orders are refused.
- **Altitude costs movement in turn-based combat.** On the character's own turn, the panel's orders and the keys (take
  off, climb, descend, land) each spend movement, a metre of movement for each metre of height, from the same budget the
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
