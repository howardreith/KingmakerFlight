# The Fly spell (Sprint 13)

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
| Spell | Transmutation, sorcerer/wizard 3 | An ordinary, non-mythic level 3 transmutation on the Sorcerer/Wizard list. With Call of the Wild 1.14.4c, its own Fly (Wizard/Sorcerer 3, also Magus and Alchemist 3 in that mod) is the spell. Flight alone carries a minimal Fly of its own | A |
| Who can learn it | Classes with the list | The spellbooks that use the Sorcerer/Wizard list. Installed game: Wizard, Sorcerer, Sage, Empyreal, Eldritch Scoundrel. Call of the Wild adds Arcanist (both books) and Crossblooded. Flight's Fly also joins the Transmutation specialist list and the five Thassilonian lists that do not oppose transmutation, as the game lists Bull's Strength. No other list is touched | A |
| Casting | 1 standard action; V, S, F (a wing feather) | One standard action through the game's own spell system: its range, targeting, arcane spell failure, interruption and slot spending. Like the installed game's harmless spells, there is no material focus | A |
| Target | Creature touched | Harmless touch: self or an ally, never an enemy. As the game's other harmless touch buffs | A |
| Saving throw, spell resistance | Will negates (harmless); SR yes (harmless) | Shown as "Will negates (harmless)". Like Bull's Strength in the installed game, an ally gets no save prompt and the spell ignores spell resistance | A |
| Duration | 1 min/level, no concentration | 1 minute per effective caster level of the real cast, the game's Extend metamagic can double it (not exercised natively). No concentration. Attacking and casting stay possible | A |
| Dispel | Dispellable | The game's Dispel Magic can remove it: the effect is a spell buff, and its caster level sets the DC | A |
| What casting does | Grants the ability to fly | Permission only: the target stays on the floor until the player takes off with it. Landing never dismisses it, refreshes its clock or spends another slot | A (no takeoff until B) |
| Speed | 60 ft; 40 ft in medium/heavy armor or with a medium/heavy load | 60 or 40 ft per move while airborne on the spell. The reduction applies once. Excess load refuses flight. Ground speed is unchanged | B |
| Maneuverability | Good | Magical, Good (+4); half-speed ascent; double-speed voluntary descent. No automatic hover, no Wings dodge AC and no blanket ground immunity | B |
| Fly check | Dex, armor and load penalty, size, Good +4, half the **caster's** level | Each part counted once: CL 5 on a Medium target with Dex +2 and no penalty gives +8, CL 6 gives +9. No Mobility, character level or duration substitutes | B |
| Ending | Expiry or dispel: descend 60 ft per round for 1d6 rounds | A controlled descent over verified support within the current 9 m envelope, which is inside even the minimum 18.288 m allowance. It costs no player movement | C |

## How the spell is found

**Call of the Wild's Fly is recognized by identity and a verified graph**, at the moment the blueprint library loads, after every mod's own content. All of the following must hold:
- `FlyAbility` `e70ed627…` is an ordinary level 3 Sorcerer/Wizard transmutation.
- It is a harmless touch spell whose single action applies `FlyBuff` `bc91b41b…` for minutes from a dispellable spell.
- That buff carries Call of the Wild's own `AddFlying`.
- The ability is on the Sorcerer/Wizard list at level 3.

Flight changes none of that mod's assets.

**Flight's own Fly** is `KingmakerFlightFlyAbility` `5c121d81…` with `KingmakerFlightFlyBuff` `eae06c42…`, both project-owned GUIDs. Its shape follows the installed game's Bull's Strength: a spell component, one list component, and one action applying a buff that lasts minutes per rank and is dispellable. The buff has no components of its own, is marked as coming from a spell, replaces itself on recast, and carries empty effect links. It is registered only when its option asks for it (`FlySpellRules.Plan`):

| Option | Call of the Wild's Fly verified | GUIDs free | Result |
|---|---|---|---|
| off (default) | any | any | Nothing registered |
| on | no | yes | Registered and listed |
| on | yes | yes | Registered but not listed: saves that refer to it still resolve, and casters never see two Flies |
| on | any | no | Refused, with the reason logged: nothing else is affected |

**An effect counts as Fly only if the spell itself made it.** The buff must be the recognized blueprint, and the buff's own context must name that spell's ability as its source.

The following are not Fly and are not recognized:
- Call of the Wild applies the same `FlyBuff` from Mass Fly, Overland Flight and copies of Fly in other features (skald spell kenning, shaman wishes, spell recollection, twinned eidolon). Those are out of scope.
- A buff added with no spell. The native run checks this as a negative control.

Each live effect is read with its exact instance, caster, effective caster level, remaining time, and active, suppressed and dispellable state.

**In Stage A a Fly effect is not a flight source**, so no takeoff can start from it. The Wings sources and their validators (`FlightSources`, `FlightSourceRegistry`) are unchanged. Stage B gives magic its own recognition path into flight. It must generalize what the Wings code assumes:
- The source list and graph check.
- The no-source log text.
- The single fixed profile (Average, ground speed, metre-for-metre descent, no per-instance bonus).
- The toggle-based action bar command.

## Removing Flight (the early missing-mod experiment)

Kingmaker's save loader resolves every blueprint GUID in the party data. An unknown GUID throws. Without the `saves-support` launch argument, nothing skips the failing element, and the load fails. A learned, prepared, placed or active Fly is stored as references to the spell's ability and buff GUIDs in the spellbook, its slots, the action bar and the buff with its cast context.

What was observed natively (runs in [the Stage A evidence](evidence/s13/STAGE-A.md)), with everyone on the ground:

| Stack | The save holds | Flight removed | Flight returned |
|---|---|---|---|
| Flight alone, Flight's own Fly (lab-enabled) | 6 references to Flight's ability and 4 to its buff (party data) | **The save does not load.** The game's `Player.PostLoad` fails and loading ends in a `LoadGameException`. No control | The same save, never rewritten, loads with every spellbook, slot, bar and effect intact. **Returning Flight is the recovery** |
| Call of the Wild, its own Fly | Only Call of the Wild's GUIDs (6 and 4), none of Flight's | Loads with identical spellbooks, slots, bars and effects; walks; saves a new slot | That new save loads identical with Flight back |

So, while Flight's own Fly is learned or held anywhere in a save, that save needs Flight to load. That is why Flight's own Fly is off by default and is a candidate blocker for ordinary use. Flight never strips a learned choice and never edits a save. With Call of the Wild, Flight adds no persistent reference of its own. The later stages must keep it that way: the recipient's command and any resume data must survive Flight's absence.
