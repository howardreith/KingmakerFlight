# The Fly spell

**Releases 0.1.5 and 0.1.6.** 0.1.5 shipped the Sprint 15 rules in this paragraph: ordinary Fly and Wings use the [revised movement controls](CONTROLS.md#direct-flight-in-sprint-15). 0.1.6 keeps every Fly spell rule on this page; what it adds (planned courses through low passages, teleport arrival heights, real-time pacing, the wing-hit check, from which a flyer bound to the spell is exempt) is in [CONTROLS](CONTROLS.md) and [MANEUVERABILITY](MANEUVERABILITY.md). A paid landing spends the descent share on actual progress. Only the unpaid final portion follows a pending ground write. A later turn cannot pay it. An expiry or confirmed dispel during the voluntary descent hands off at the current height to the existing protected descent. Mass Fly ([below](#mass-fly-sprint-24)) is offered under the same Spell flight option since Sprint 24 (unreleased); before that the [shared Mass Fly trial](evidence/s15/INVENTORY.md#mass-fly) was restricted to an explicit isolated harness request. Keep a separate save before learning standalone spells. A learned spell still needs its defining build after landing or turning an option off.

**Sprint 14, isolated experiment.** See the [current rules](#flights-own-fly-in-ordinary-play-sprint-14), [candidate 5 results](evidence/s14/F4.md) and [level-up practice](evidence/s14/PRACTICE-5.md). The [candidate 4 flight practice](evidence/s14/PRACTICE-4.md) uses its own build and saves. Keep a separate save before learning. A character who learns standalone Fly needs Flight installed even when grounded and the option is off. The Stage A registration table below describes the earlier lab build.

The goal is a character without Wings flying because a caster gave them *Fly*. This page records the rules Flight implements and where they come from, how the spell reaches a character, and what removing Flight does to a save that holds it. Sprint 13 is built in four dependent drafts:

- **A:** learn, prepare and cast.
- **B:** recipient controls and pricing.
- **C:** safe end of flight.
- **D:** saves and qualification.

The **Stage** column below says which draft delivers each rule.

Sources:
- [PF1 Fly, Core Rulebook p. 284](https://aonprd.com/SpellDisplay.aspx?ItemName=Fly)
- [PF1 Fly skill, p. 96](https://aonprd.com/Skills.aspx?ItemName=Fly)
- [Paizo Core Rulebook FAQ on flight](https://paizo.com/paizo/faq/v5748nruor1fm)

## Rules and adaptations

| Rule | Tabletop (PF1) | Kingmaker Flight | Stage |
|---|---|---|---|
| Spell | Transmutation, sorcerer/wizard 3 | An ordinary, non-mythic level 3 transmutation on the Sorcerer/Wizard list. With Call of the Wild 1.14.4c, its own verified Fly is the spell. The original Sprint 13 definition was confined to the lab. Sprint 14 offers it through the experimental option | A |
| Who can learn it | Classes with the list | The spellbooks that use the Sorcerer/Wizard list. Installed game: Wizard, Sorcerer, Sage, Empyreal, Eldritch Scoundrel. Call of the Wild adds Arcanist (both books) and Crossblooded. Stage A joined only the shared list. See Sprint 14 below for eligible class and specialist lists | A |
| Casting | 1 standard action; V, S, F (a wing feather) | One standard action through the game's own spell system: its range, targeting, arcane spell failure, interruption and slot spending. There is no material focus, as with the game's other harmless spells | A |
| Target | Creature touched | Harmless touch: self or an ally, never an enemy or a point | A |
| Saving throw, spell resistance | Will negates (harmless); SR yes (harmless) | Shown as "Will negates (harmless)". Like Bull's Strength in the installed game, an ally gets no save prompt and the spell ignores spell resistance | A |
| Duration | 1 min/level, no concentration | 1 minute per effective caster level of the real cast. No concentration. Attacking and casting stay possible. The game's Extend metamagic can double the duration; that was not exercised natively | A |
| Dispel | Dispellable | The game's Dispel Magic can remove it: the effect is a spell buff, and its caster level sets the DC | A |
| What casting does | Grants the ability to fly | Permission only: the target stays on the floor until the player takes off with it. Landing never dismisses it, refreshes its clock or spends another slot | A (no takeoff until B) |
| Speed | 60 ft; 40 ft in medium/heavy armor or with a medium/heavy load | 60 or 40 ft per move while airborne on the spell. The reduction applies once. Excess load refuses flight. Ground speed is unchanged | B |
| Maneuverability | Good | Magical, Good (+4); half-speed ascent; double-speed voluntary descent. No automatic hover, no Wings dodge AC and no blanket ground immunity | B |
| Fly check | Dex, armor and load penalty, size, Good +4, half the **caster's** level | Each part counted once: CL 5 on a Medium target with Dex +2 and no penalty gives +8, CL 6 gives +9. No Mobility, character level or duration substitutes | B |
| Ending | Expiry or dispel: descend 60 ft per round for 1d6 rounds | A controlled descent over verified support within the current 9 m envelope, which is inside even the minimum 18.288 m allowance. It costs no player movement | C |

## How the spell is found

**The inventory comes first, with Flight's own Fly off** (`s13-spell-inventory`). The scenario reads the whole library as the game and any staged mod built it, with nothing of Flight's registered. It finds flight-granting abilities by what their effects do, not by their names: an action that applies a buff carrying AddFlying (from any assembly), a Wings identity, or the Airborne feature. The Wings identities are the product's 14 declared Wings buffs: all 14 must resolve and be recognized, and Bull's Strength's buff must not be (the detector's controls). For each one it records every list and level it is on, and the assemblies of the buff's components. It also records:
- the spellbooks that use the Sorcerer/Wizard list;
- flight-like names;
- the debug jumps FlyTest and FlyTrampleTest, excluded;
- any unreadable blueprint.

Results:
- **Flight alone:** no listed spell grants flight.
- **Call of the Wild:** the only one at Sorcerer/Wizard level 3 is that mod's `FlyAbility`.

**An existing Fly is absent, verified or incompatible** (`ExistingFly`). The decision is made when the library loads, after every mod's own content.

Call of the Wild's Fly is verified only when its identity and its behaviour-critical graph match (`FlyGraph.Problem`, with offline negative cases):
- `FlyAbility` `e70ed627…` is an ordinary level 3 transmutation on the Sorcerer/Wizard list.
- It is a harmless touch on self or an ally, cast as one standard action (not swift, move, free or full-round).
- Its single action applies `FlyBuff` `bc91b41b…` to the target, not the caster, for minutes per caster level. The duration's rank must be the caster level as is: no rank config for it, or one based on the caster level with no progression, minimum or maximum. Call of the Wild's has one, `CasterLevel`, `AsIs`.
- That buff is a dispellable spell effect carrying Call of the Wild's own `AddFlying`.

Any other listed Fly, or Call of the Wild's with another graph, is incompatible. It is not recognized, and Flight adds no second Fly beside it. Flight changes none of that mod's assets.

**Historical Stage A registration in Sprint 13.** It is `KingmakerFlightFlyAbility` `5c121d81…` with `KingmakerFlightFlyBuff` `eae06c42…`, both project-owned GUIDs, and there is no player option for it. It is registered only when a run the lab launched in its isolated copy asks before the library loads: the launcher's request argument and the copy's own company identity must both be present. Its shape follows the installed game's Bull's Strength: a spell component, one list component, and one action applying a buff that lasts minutes per rank and is dispellable. The buff has no components of its own, is marked as coming from a spell, replaces itself on recast, and carries empty effect links. The registration plan (`FlySpellRules.Plan`):

| Lab request | Existing Fly | Result |
|---|---|---|
| none (every ordinary session) | any | Nothing registered, no text added, no spell hook kept |
| yes | absent | Registered and listed on the Sorcerer/Wizard list at level 3 |
| yes | verified | Registered but not listed: no second Fly |
| yes | incompatible | Withheld: nothing registered |
| yes | (a project GUID taken, or no level 3 on the list) | Refused, with the reason logged |

**Hooks.** The library hook removes itself after its single pass. The localization hook is installed only when Flight's own Fly is registered. Unloading Flight removes both; both are measured natively after the loader's unload.

**An effect counts as Fly only if the spell itself made it.** The buff must be the recognized blueprint, and the buff's own context must name that spell's ability as its source.

The following are not Fly and are not recognized:
- Call of the Wild applies the same `FlyBuff` from Mass Fly, Overland Flight and copies of Fly in other features (skald spell kenning, shaman wishes, spell recollection, twinned eidolon). Except Mass Fly (recognized since Sprint 24, [below](#mass-fly-sprint-24)) and Overland Flight (recognized since Sprint 25, [below](#overland-flight-sprint-25)), those are out of scope.
- A buff added with no spell. The native run checks this as a negative control.

**In Stage A a Fly effect is not a flight source**, so no takeoff can start from it. The Wings sources and their validators (`FlightSources`, `FlightSourceRegistry`) are unchanged. Stage B gives magic its own recognition path into flight. It must generalize what the Wings code assumes:
- The source list and graph check.
- The no-source log text.
- The single fixed profile (Average, ground speed, metre-for-metre descent, no per-instance bonus).
- The toggle-based action bar command.

## Removing Flight (the early Sprint 13 missing-mod experiment)

Kingmaker's save loader resolves every blueprint GUID in the party data. An unknown GUID throws. Without the `saves-support` launch argument, nothing skips the failing element, and the load fails. A learned, prepared, placed or active Fly is stored as references to the spell's ability and buff GUIDs in the spellbook, its slots, the action bar and the buff with its cast context.

The trials record every party member by identity and compare it with the producer's own record:
- each spellbook's known spells by GUID per level, prepared slots and spontaneous uses;
- each action bar entry, and whether it is still usable from its spellbook;
- the Fly effects: spell, caster, caster level and time left;
- level, hit points, ability scores, features, abilities, toggles, equipment and whether the character is on the ground.

Each trial also lists every GUID in the archive's party and player data that resolves to no blueprint in that process.

What was observed natively (runs in [the Stage A evidence](evidence/s13/STAGE-A.md)), with everyone on the ground:

| Stack | The save holds | Flight removed | Flight returned |
|---|---|---|---|
| Flight alone, Flight's own Fly (lab) | References to Flight's ability and buff in the party data | **The save does not load.** Exactly Flight's two GUIDs are unresolved, and nothing else is. The game's load ends in a `LoadGameException` with no control. The input archive is unchanged and nothing is written | **Recovery:** the same save, never rewritten, loads with every member as saved when Flight returns in the configuration that wrote it: a lab run of the same build with Flight's Fly registered. The fast-start fixture, never written by any trial, is the pre-learning recovery save |
| Call of the Wild, its own Fly | Only Call of the Wild's GUIDs, none of Flight's | Loads with every member as saved and nothing unresolved; walks; saves a new slot | That new save loads as saved with Flight back |

Sprint 13 required the original lab registration to restore a standalone save. Sprint 14 keeps those definitions available with the option off. The missing-mod boundary remains.

## Flight's own Fly in ordinary play (Sprint 14)

Call of the Wild is optional. When no mod supplies a Fly, Flight supplies its own; when a verified provider does, its Fly is the spell and Flight never adds a second one. Three decisions are kept apart (`FlySpellRules.Resolve` and `FlySpellRules.CanFly`):

| Concern | Rule | Why |
|---|---|---|
| Resolve saved references | Register the project ability and buff even with the option off, a verified provider, or an ambiguous Fly. Refuse a taken project ID. The isolated inventory explicitly suppresses registration. | Installed saves can refer to the original ID. Neither a provider change nor a new option setting converts the character. |
| Offer a spell to learn | When Flight is active with spell flight chosen and no other Fly present, join the level 3 shared list and eligible class or specialist lists. With a verified provider keep Flight's own spell unlisted. An ambiguous Fly prevents offers. | Keep one choice and leave unrelated spells alone. |
| Take off and resume | Require active Flight, the option or an explicit lab request, compatible registration and a bound, recognized cast. The recipient retains the original source. | Disabling spell flight leaves learned spells intact. Ambiguity blocks this entry and leaves Wings independent. |

On the pinned standalone stack, Flight joins the shared Wizard list, Magus, the Transmutation specialist list and five Thassilonian schools (Abjuration, Conjuration, Evocation, Necromancy and Transmutation). The additional lists need class, archetype or feature ownership, only shared third-level spells, at least half of the shared third-level transmutations and no existing Fly. Armag's Blade has a spellbook of its own and no qualifying class. It receives no offer. A class feature can replace a spellbook, as the Thassilonian schools do.

The option is off by default, saved with the mod's other options, and can be changed only with everyone on the ground and no flight order or takeoff under way.

**Disabling Flight in Unity Mod Manager.** With everyone grounded, disabling Flight withdraws its own Fly from new level-up choices while keeping the preference and registered definitions. A successful unload withdraws those choices too. Re-enabling restores one offer per eligible list when the option is on. A provider's own spell remains available.

**Adding Call of the Wild after learning Fly.** The original spell still works after a rest. While Flight is active, a spellbook that already knows standalone Fly cannot spend another level-up choice on Call of the Wild's verified Fly. This protection works even with the Spell flight option off. Other eligible books can still learn the provider's Fly, including a separate book on the same character.

Disabling or unloading Flight removes that protection. If a book already knows both spells, it keeps both. Adding Call of the Wild does not remove the original dependency on Flight.

**Removing Flight.** Landing does not clear known spells, preparations, shortcuts or active casts. Reinstall the tested version to recover the untouched standalone archive, or use the pre-learning save. Adding Call of the Wild later leaves the original dependency intact. A character that learned only the provider spell can keep that provider installed throughout the tested Flight removal, walk, resave, cold reload and return. No trial removes the provider itself.

## Overland Flight (Sprint 25)

Unreleased (Sprint 25's draft). Overland Flight is the fifth-level Wizard and Sorcerer spell that lets its caster alone fly for an
hour per caster level. It follows Flight's own Fly and the same **Spell flight** option (off by default):

- **Which spell.** With Flight alone, Flight's own Overland Flight is offered on the eligible fifth-level lists only while the option
  is on and Flight is active. With the verified Call of the Wild provider installed, Flight offers none of its own; the provider's
  Overland Flight is the game's one choice and Flight recognizes its effect as a flight source only while the option is on. Turning
  the option off takes Flight's spell off the lists for new choices; characters who learned it keep it.
- **Casting.** One standard action on the caster; an ally cannot be chosen. Duration: one hour per caster level.
- **Flying.** The caster's own **Fly** command on its action bar takes off and lands, as for Fly, at 40 feet per move, or 30 in
  medium or heavy armor or with a medium or heavy load, with average maneuverability (the Fly spell's is good). Landing does not
  end the spell. The command's hint names Overland Flight and its time left. Overland travel on the world map is the game's own
  and unchanged.
- **Saves.** A character who learns Flight's standalone Overland Flight needs Flight installed to load that save, as for Fly; keep a
  save from before learning. A provider spell learned with the provider installed depends on the provider, not on Flight.

Evidence: [Sprint 25](evidence/s25/README.md): the Sorcerer's access and spontaneous cast, the reduced speed in medium armour, a
dispel and the natural end pass natively on both stacks. Not yet qualified: rest, area transitions, a recast, cold resume, the pilot's
measurements and the acquisition and recovery cases listed there.

## Mass Fly (Sprint 24)

Unreleased (Sprint 24's draft). Mass Fly is the seventh-level Wizard and Sorcerer spell; it follows Flight's own Fly and the same
**Spell flight** option (off by default):

- **Which spell.** With Flight alone, Flight's own Mass Fly is offered on the seventh-level lists only while the option is on and
  Flight is active. With the verified Call of the Wild provider installed, Flight offers no Mass Fly of its own; the provider's Mass
  Fly is the game's one choice, and Flight recognizes its effect as a flight source only while the option is on. Turning the option
  off takes Flight's Mass Fly off the lists for new choices; characters who learned it keep it.
- **Casting.** One standard action on a point at close range. Flight's standalone spell chooses the nearest living, targetable
  allies within 30 feet of the point, up to one per caster level, all within 30 feet of one another (in three dimensions); ties are
  broken by the character's identity. While the spell is being aimed the readout lists the allies expected to receive it; it uses
  the book's caster level, while the cast itself uses the effective level. Call of the Wild's Mass Fly keeps its own selector and
  effects. Duration: 10 minutes per caster level (130 minutes at level 13).
- **Flying.** Each recipient flies on its own effect, exactly as on Fly: its own **Fly** command on its own action bar, its own
  speed, turn budget and landing. A dispel of one recipient's effect lands that recipient under the spell's protected descent; the
  others fly on. Moving apart or landing does not end the spell.
- **Saves.** A character who learns Flight's standalone Mass Fly needs Flight installed to load that save, as for Fly; keep a save
  from before learning. Adding Call of the Wild later does not replace the learned spell. A provider spell learned with the provider
  installed depends on the provider, not on Flight. Removing the provider is not supported.

Evidence: [Sprint 24](evidence/s24/README.md): the four cold processes per stack (save and restore of both and of one recipient)
pass. Not yet qualified: the Sorcerer's cast, the target cap and spacing cases, the natural end through the clock, a cast after rest,
the formation reversal, and the ordinary acquisition and recovery cases listed there.

## Flying on the spell (Stage B)

A live Fly effect makes its recipient able to fly. The effect is the one Stage A recognizes: the stack's verified Fly buff, applied by that spell's own ability, with its caster and a positive caster level. Mass Fly, Overland Flight and any copy are not this spell, and a buff added without a cast is not recognized. The flight is bound to that exact effect instance. It never moves silently to another source: if the bound effect goes, the flight's source is gone (Stage C decides what happens then).

**Only in an authorized lab run, or with the player's option (Sprint 14).** Flight must be active and either the authorized lab request or the experimental **Spell flight** option must be on (`FlySpell.FlightAdmitted`, above). Otherwise the spell stays an ordinary spell: Call of the Wild's Fly is still verified, learned, prepared, cast and recognized, but Flight draws no command for it, does not take off on it and does not resume a flight on it. The Wings work as before. The `s13-fly-unrequested-open` negative control shows this on Call of the Wild with the defaults (from Sprint 14 it also records Flight's own Fly registered for saves but not offered, and the option off).

### Which source a command uses

| Command | Source |
|---|---|
| The recipient's Fly command | That character's Fly effect, or nothing. It never takes off on Wings. |
| The Wings action (its toolbar icon, with its own activation) | The Wings only, never the spell. On a flight held by the spell it refuses ("Wings: refused: flying on the Fly spell; land with its own Fly command first") and changes nothing. |
| Generic takeoffs (the height keys, Ctrl aiming, Shift step, the panel, the controller) | The Wings exactly as before when any are active. Otherwise the Fly effect with the most time left. |

The chosen source shows in the command's tooltip and in the flight panel's status ("Flying at 3.0 m (9.8 ft) on the Fly spell."). The Wings icon is lit only for a flight on the Wings and the Fly command only for a flight on its own effect. The Fly command refuses a flight that is on Wings ("flying on another source; land with that source's own command first").

### The recipient's command

While a Fly effect is on a character, or carries it, that character's action bar shows a Fly command in its first empty slot. The caster's bar shows nothing unless the caster is also the recipient. When a shortcut is put where the command shows, the command moves to the next empty slot and the bar is redrawn. On a bar with no empty slot at all (140 places), the command is placed over the bar's last place. That place's own stored shortcut is not touched and shows again when the spell ends or a slot is freed, and a drop onto it is refused while it is covered. (The full-bar placement, its takeoff and landing are measured through the product's placement and the command's own click, not through the drawn bar: the game draws only the bar's visible page.)

- **Icon and tooltip:** the spell's own icon. The tooltip gives the next order (take off, or land), its price or why it is refused, and the spell's time left.
- **Light:** lit only while the character is airborne on that effect.
- **Click:** on the ground it takes off to 0.5 m on the spell. In the air it lands, paying the displayed descent. Landing never ends the spell, refreshes its clock or spends a slot or use.
- **Never stored:** the command is drawn by the bar at run time and is never written into the character's slots. A store of it keeps an empty slot, and a drag of it is refused. The command adds no stored shortcut. The original learned spell and its effects still have saved references.
- **Held press:** a press is bound to the exact command (its effect), to the order it showed, to the selection, and to the order's terms (below). A press released after any of these changed does nothing.
- **A press holds a height only for its own landing (Pro's W1, Stage D round 3).** A press on either toolbar action (the Fly command or the Wings action) holds the flight's height only when its click would land that flight from its own source. The hold is bound to the exact order it held. A press whose click is refused (the wrong source's icon during the other source's climb, or any other refusal) holds nothing, so the order under way keeps its progress, arrival, message and final charge. Only the press that took a hold releases it, and a stale release never rebases a newer order. A refused press is still bound to everything it showed except a height it never held.

### Speed

| Airborne on the spell | Speed per move (one 3 s move action) |
|---|---|
| No armor or light armor, and a light load | 60 ft: 6.096 m/s, 18.288 m per move |
| Medium or heavy armor, or a medium or heavy load | 40 ft: 4.064 m/s, 12.192 m per move |
| Overloaded | The takeoff is refused |

The reduction applies once even when armor and load both qualify. On the ground the character's own speed applies; the spell changes nothing there.

**Restrictions still apply.** The spell's 60 or 40 ft is the flyer's base speed; the game's own restrictions (staggered, slowed, entangled, difficult terrain) still reduce it, exactly as on the ground. Prices, the takeoff from the ground and the pilot's threshold all use that effective speed: halved, 60 ft flies as 30 ft (measured with the game's own Slowed condition as test setup; a flyer is immune to difficult terrain on both stacks' Fly).

### Height prices

H is the horizontal distance and V the height change, in metres of movement.

| | Up | Down |
|---|---|---|
| Fly spell, pilot off | H + 2V | H + V/2 |
| Fly spell, pilot on | max(H, V) + V | max(H, V/2) |
| Wings, pilot off | H + 2V | H + V |
| Wings, pilot on | max(H, V) + V | max(H, V) |

Sprint 15 revises the Wings climb with the pilot off. Both sources use game-time takeoff, ascent, descent and landing through player controls. A verified expiry or dispel during voluntary descent transfers the remaining distance to protected descent. The gameplay figures that follow describe the earlier tested builds.

These rates price every height change on the spell:
- the height keys and Shift step;
- aimed orders and their quotes;
- the 0.5 m takeoff, priced on its own, and a takeoff to a greater height as that takeoff plus the climb from 0.5 m at the climb rate (also for the direct `TryTakeOff`, which follows the command path on the spell). With the pilot on, the climb above 0.5 m of a takeoff on the spell is a climb like any other (a Wings takeoff keeps its own rules: no check): its check (DC 20 for a vertical climb) is rolled before anything is charged, and a failure refuses the takeoff and blocks steep climbs for the rest of the turn. The 0.5 m takeoff itself never rolls;
- a voluntary landing, which pays its displayed descent at the double-speed rate ("(double speed)" in the quote, which names the whole drop as the altitude and half of it as the cost).

In turn-based combat every price is charged at the flight's effective speed: airborne on the spell its 60 or 40 ft with any restriction, and for its takeoff from the ground the same (not the ground speed). An order that changes height is settled at exactly its displayed total. A level order (a move only, a corner) is charged by the game's own walk, which can overrun its displayed total by up to about 17 cm (measured 10.153 m for a 10 m order, 4.693 m for a 4.524 m corner). An order 10 cm short of its total is refused before the click, and nothing is spent.

**An approval is for its terms.** An aimed order, a held Fly or panel press, a panel plan and a climb key's confirmation are approved on terms: the effective speed they were priced at, the exact source (the flight's own in the air, the one a takeoff would use on the ground), the flight, and the turn. Clicked or released after any of these changed (a restriction halved the speed, the effect was replaced, the turn ended), they are not carried out. Nothing is spent, nobody moves and nothing is rolled; a fresh look and click on the new terms is. A climb key's second press after such a change shows the preview again instead of rolling.

### The Fly check

With the pilot on, the check is Dex + the signed armor and load penalty + size + Good maneuverability (+4) + half the caster's effective caster level, read from the live effect. Each term counts once. A Medium character with Dex +2 under CL 5 has +8 (observed natively, with the forced roll drawn: "Fly d20 20 +8 = 28 vs DC 15"); under CL 6, +9 (offline).

The pilot's threshold for staying aloft (half a normal move) is the flight's: a turn begun on the ground and flown on the spell is judged at the spell's effective speed from its takeoff on (6 m flown at 60 ft is slow flight, not the routine flight it would be at a 30 ft ground speed). Only a takeoff on the spell sets it: a Wings flight is judged at its turn's own threshold (the character's own speed at the turn's start), as before, even when it lands and takes off again after a speed change, and when it follows a flight on the spell in the same turn.

**Another stack's Fly may do more.** Call of the Wild's `FlyBuff` raises the recipient's ground speed (30 to 40 ft observed, on the ground in turn-based combat and out of it); that is the mod's own effect. Flight changes speed only while the recipient is airborne on the spell, so on that stack a ground-start takeoff is measured from a 40 ft ground speed.

## When the spell ends in flight (Stage C)

When the exact Fly effect a flight is bound to is removed, Flight decides at that moment why (`FlyDescent`, from the game's buff-removal event):

| Cause | How it is told | What the flight does |
|---|---|---|
| **Dispelled** | A successful Dispel Magic rule naming that effect is running | Descends (below) |
| **Expired** | No rule is running and the effect's end time has been reached | Descends (below) |
| **Other** | Anything else: a recast or another caster's Fly replacing it, death, rest, a removal effect | The existing release, exactly as for a lost source: free, with no descent and no silent move to another source |

Each end is resolved once. Voluntary landing, the pilot's failures, death, incapacitation, suppression, an area change, an unload and the real-time combat fallback keep their own existing outcomes.

**The descent.** On expiry or a successful dispel the flight keeps its single owner:
- Its order ends at once: the leg is dropped, the move and the character's own walk stopped where they are, and what it earned is settled once.
- It drifts straight down at 60 ft per round (3.048 m/s) of game time through the owner's own uncharged height write: no player movement is spent and no extra turn is taken.
- It is continuous to the ground: through the last half metre too, below the player's own minimum height, by the owner's guarded write. When the floor's own clearance is reached within 0.15 m of the support it has reached the ground and is released free (a missing, different or unverified floor is never contact: it is a refusal, at any height); it is reported as landed only when the controller's own release of the lost source restored the carrier itself (no other writer, nothing left unchanged) and placed the character on the ground, unowned; a placement still pending is waited for, and any other release is reported with the controller's own words. From 9 m (the envelope's top) it takes 2.95 s of game time. The PF1 grace of 1d6 rounds (at least 60 ft) always covers the envelope.
- The game's own time drives it. A paused game advances it not at all. In turn-based combat the game's clock stands still during a turn and moves between turns, while each frame still passes game time as a move does: a descent begun on the flyer's own turn runs during that turn, and one begun between turns runs as the time passes.
- While it lasts, the character's flight orders, aimed orders (whatever other source, such as Wings, is active, and with none), direct height changes, quotes and the player's own move orders are refused ("the Fly spell has ended: the character is drifting down to the ground"), the descent's reason before any other (before the pilot's move guidance and before an aim's cancellation for the lost source); nothing needs to be pressed. The Fly command shows that text, lit. A compulsory move (a frightened or panicked character) is not the player's and is not refused. The pilot's turn-end checks and landings leave a descending flight alone.
- A refused height write (another writer; a missing, different or unverified floor at any height; the floor's clearance more than 0.15 m above the support) ends the hold, and the existing guarded release decides; the descent is then reported as stopped or released by another cause, never as a landing.
- A save asked for during the descent is refused by the save's own source check (Stage D measures it).
- No fresh spell is ever made to finish a descent.

**Recasts and other casters.** A recast, or a second caster's Fly, replaces the effect through the game's own stacking. The flight on the old effect takes the existing free release (no descent, no transfer), and the new effect is then available to the recipient's Fly command.

**A loss of all actions.** A character flying on the spell who loses all its actions (helpless, stunned, dazed, or a can't-act condition, read from the game's own state) has no flight source left: the existing free release puts it on the ground at once, during a descent as well. This is an adaptation pending general falling rules. Movement-only restrictions (slowed, entangled, can't move) are not a loss of all actions. The Wings keep their own behavior.

**Wings beside the spell.** A flight on the spell whose effect runs out descends on the spell, even with Wings on; it is never moved onto the Wings. The Wings stay on and can take off afterwards.

## Saves of a spell flyer (Stage D)

A flight on the Fly spell is saved and resumed through the Sprint 12 save contract, with no format change:
- **What a save records:** the flight's exact effect by its reference in the save's own graph, with its blueprint, its end time (the time left), the recipient, the floor and the airspace, beside the flight's height, as for Wings.
- **On resume:** the saved reference must resolve to an effect of the same blueprint with exactly the saved end time and time left, and it must still be the verified spell's own: the stack's recognized Fly buff, applied by that spell's ability, with a positive caster level and a caster that resolves to a unit in this game, all from the cast's own context as the save restored it (nothing derived from the duration or the character's current statistics). The flight is saved with its cast (the ability, the caster, the recipient and the cast's effective caster level, in Flight's own snapshot), and the loaded effect's own context must match it exactly: another caster that resolves in the game, a changed positive level, another recipient or ability, or a spell row saved without its cast is refused, with no altitude write, while any other flyer's row is decided on its own. Spell flight must also be admitted (the player option or an authorized lab request), and the recipient must not be overloaded (the spell carries at most a heavy load). The resume's diagnostic is written only after the final check. The flight then resumes on that same effect: never extended, recreated or guessed. Otherwise the resume is refused through the Sprint 12 path, and the save's own grounded projection leaves the character on the ground. (These refusals are source checks on the Sprint 12 resume; the native trials exercise the successful resume.)
- **One rule for flying and resuming (Stage D round 3):** the same valid-cast rule decides whether a Fly effect is a flight source in play (live source selection) and whether a saved flight on it resumes: the recognized spell's own buff from its ability, a positive caster level, a caster that resolves to a unit in this game, an active, unsuppressed and unexpired effect, and spell flight admitted. Resume adds the load rule. The saved graph is the loaded effect's own context, so a different caster level cannot appear without a different effect. A character overloaded while already airborne keeps its flight and its landing control; it cannot take off again, and a save of it does not resume in the air.
- **Unchanged:** the grounded projection of every save, the rejection of a late write, the hold during an unload and the save's single final check.
- **During a descent** (the spell ended in flight, Stage C) a save is refused before any slot is prepared: "Flight could not save here. Stop on clear ground and land before saving." Once the character is on the ground, the next save succeeds.

**Without Flight.** A save made while a character flies on Call of the Wild's Fly loads without Flight installed: the character stands on the ground with that mod's Fly still on it as an ordinary buff, walks, and saves. With Flight restored, that save loads with the same effect still running, and the spell's own command takes off again.
