# Flight controls (Sprint 1, experimental)

Kingmaker Flight 0.0.x is an experimental prototype. It raises a selected party character to a chosen height, keeps it
there while it moves along its ordinary ground route, and lands it again. It is not a flight spell and has no rules
cost yet.

## Use

Select one or more party characters, then:

| Key | Effect |
|---|---|
| **PageUp** | Grounded: take off to 3 m. Flying: climb 1 m (up to 9 m). |
| **PageDown** | Descend 1 m (down to 0.5 m; landing is separate). |
| **End** | Land. |

While a selected character flies, a readout at the upper left shows its height; refused commands explain why there.
Move orders work as usual: a flying character follows its normal ground path at its current height.

Keys are ignored in dialogue, cutscenes, menus and while a text field or the mod manager window has the keyboard.

## Support boundary of this build

- Controllable party members only. Tested natively with one humanoid (the fixture's main character) in one open area.
- **Combat: turn-based only.** The supported combat mode is the game's native turn-based combat. A character flying
  when turn-based combat starts stays airborne. When real-time combat starts, every flying character lands, and so does
  every flyer if combat switches from turn-based to real time. In this build the flight keys are still refused during
  combat; altitude changes in combat, with their movement cost, are the next piece of work.
- **Reach.** Height counts toward reach as the game already measures it: a height difference up to 1.5 m counts as
  nothing, and above that as half its size. A melee attack that height alone keeps out of reach is refused at once,
  before the attacker moves, whether the flying character attacks or is attacked. When you order such an attack,
  Flight's display says why ("attack refused, target is beyond vertical reach"). Ranged attacks work as usual when range
  and sight permit. This is tested on level ground only.
- No movement cost, airspace ceiling or obstacle rules yet: movement keeps the ground route's constraints.
- **Land before saving.** The game saves each character's height with the character, but Flight does not save that
  it owns that height. A save made while a character flies reloads with the character still raised, at a height
  Flight does not own: PageUp refuses to take off over it, PageDown and End have nothing of Flight's to change, and
  Flight does not clear it. Airborne save and reload is unsupported in this build: land every character before
  saving, and test with disposable saves. Area changes land every flying character first.
- No hover pose; the character keeps its ordinary animation at height.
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
