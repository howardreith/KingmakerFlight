# Maneuverability (Sprint 07)

This maps each Pathfinder First Edition Fly rule to what this build does with it, its scope and its evidence. Rules
source: the PF1 Fly skill (Archives of Nethys, *Core Rulebook* skills; d20pfsrd, Fly). The charter's §4 adapts the
rules to a real-time computer game; the choices marked **pilot** below are Sprint 07's provisional CRPG adaptations for
the owner's evaluation, not settled rules.

The maneuverability pilot is **off by default**. With it off, flight behaves as in 0.1.2: no Fly checks, no turn fees,
ascent and descent at one metre of movement per metre of height.

## The untrained Fly check

| Pathfinder | This build | Evidence |
|---|---|---|
| Fly = ranks + Dex + armor check penalty + size + maneuverability + bonuses | **Untrained Fly** (charter §4, until a real Fly skill exists): d20 + Dexterity modifier + signed armor check penalty + size modifier + the profile's maneuverability modifier + verified source bonuses, each counted once. No ranks, no Mobility, no Athletics, no AC bonuses | `FlyModifier.Compose`; `ManeuverabilityTests`; native `s07-rules-open` |
| Dexterity modifier | The attribute's own bonus (`ModifiableValueAttributeStat.Bonus`) | `s07-rules-open`: flyer Dex 15 → +2, ally Dex 12 → +1 |
| Armor check penalty (armor, shield, load) | Read from the game as it applies it: only the penalty modifiers the body armour and the shield's armour component added themselves (their own modifier lists) and the encumbrance part's load modifier, each on `SkillMobility`, combined by the game's own stacking rules (`ApplyModifiersFiltered`). An enchantment's bonus on the armour is not among them | `s07-rules-open`: scale mail −4 and light shield −1 (−5 as worn); standard chain mail alone −5 (its own penalty); with a standard heavy shield −7 (−5 −2). The game's load penalty is −3 (medium) or −6 (heavy) as its own modifier; no loaded character was measured (0 in every run) |
| Size: Fine +8 … Medium +0 … Colossal −8 | `FlyRules.SizeModifier`, from `UnitState.Size` | Unit test for all nine; native: Medium only |
| Maneuverability: Clumsy −8, Poor −4, Average +0, Good +4, Perfect +8 | `FlyRules.Modifier` | Unit test |
| A tie succeeds | Total ≥ DC succeeds | Unit test |
| Unavailable input | If any reading cannot be made the modifier is **unavailable**: an order that needs a check is refused with that reason. Nothing is filled in | Unit test (`AMissingReadingMakesTheModifierUnavailableNotZero`) |

## Source profiles

Every recognized source has a profile (`ManeuverProfiles`, charter §4). None of the Wings states a fly speed,
maneuverability, hover ability or Fly bonus, so these values are adaptations:

| Field | The 13 toggled Wings | The mutagen's Wings |
|---|---|---|
| Status | Red Draconic: **qualified** (played natively); the other twelve: **profiled** by identity (same verified component graph and toggle settings), not played themselves | **Unqualified**: no toggle applies it; what grants and ends it was not traced. The pilot does not apply to a flight on it (0.1.2 rules) |
| Propulsion | Winged | Winged |
| Fly speed | The character's effective movement rate (**adaptation**: the Wings state none) | — |
| Load restrictions | None stated by the source; load still enters the check through the armor check penalty | — |
| Maneuverability | Average (+0) (**adaptation**: the charter's default when the source states none) | — |
| Automatic hover | No | — |
| Minimum forward movement | More than half of one normal move to stay aloft without a check | — |
| Turning | Pilot table below | — |
| Ascent / descent | Ascent at half speed (2 m of movement per metre risen), descent at normal speed (1 per metre) | — |
| Source bonus | None | — |
| Duration | While the Wings toggle is on (a class feature with no duration of its own; Red played in S03) | Not traced |
| Loss | The flight's free source-lost landing (Sprint 03) | Not traced; Flight releases a flight whose source ends |
| Unsupported | Winged damage (DC 10 or lose 10 ft), collision (DC 25), wind, falling | — |

**Several active sources.** With the pilot on, a takeoff chooses the first active recognized source in the canonical
order (`FlightSources.Supported`, `SourceChoice`), never the order buffs are stored in. With the pilot off, the first in
storage order, exactly as in 0.1.2. The flight stays bound to that exact
buff instance. If it ends, the flight ends with it (the free landing) even while another recognized source is still
active; the profile does not transfer and profiles never stack. A new takeoff chooses again. Native: `s07-rules-open`
gives the flyer the mutagen's Wings first and Red Wings second; with the pilot off the mutagen's are chosen (0.1.2), with
it on Red (Qualified); the takeoff binds Red; ending Red lands the flyer although the mutagen's Wings remain, and the
grounded profile is then the mutagen's (Unqualified), which gives no Fly modifier. The Wings toggles
share an activatable group, so two toggled Wings cannot be on together; the mutagen's buff can coexist with one.

## Turns and movement, as the engine has them

- **A new acting turn** is `CombatController.StartTurn(unit)`, which builds a new `TurnController` for every turn and
  assigns it as the current turn. **A turn ends** in `TurnController.End()` (manual end, automatic end when the unit has
  nothing left, and forced ends all arrive there). Native (`s07-rules-open`, both stacks): every turn of five or four was
  a new turn object, each ended through `End`, and every current-turn assignment came from `StartTurn`; no turn object
  was replaced otherwise in those rounds. The game's click prediction builds no turn object.
- **One normal move** is the current effective speed (`CurrentSpeedMps`, which reflects conditions such as
  entanglement) over one move action, which the engine counts as 3 s (`TurnController.TickMovement`). Native: 2.032 m/s
  × 3 s = 6.096 m = Speed 20 ft (in scale mail), the game's own move-action range at the start of the turn; a fresh turn
  holds 6 s of movement, 12.19 m (a move action and the standard action used as a move). The threshold is sampled once,
  when the turn is first seen (PR B).
- **A turn taken away without `End`** (the current turn cleared or replaced outside `StartTurn`, as delaying initiative
  does) is recorded as closed without end and announced to consumers as the turn's close.

## The pilot rules (Sprint 07, off by default)

To be completed with PRs B and C: travel accounting, turn and climb charges, order checks and the end-of-turn sustain
check, each with its evidence.

| Situation | Movement | Fly check |
|---|---|---|
| Meaningful bend up to 45° | 5 ft | None |
| More than 45°, less than a reversal | 5 ft | DC 15 |
| 180° reversal | 10 ft | DC 20 |
| Rise up to 45° | Half-speed ascent | None |
| Rise over 45°, or a vertical-only climb | Half-speed ascent | DC 20 |
| Descent | Normal speed | None |

| Actual horizontal flight this turn | End of turn |
|---|---|
| Zero | Hover, DC 15 (unless the source grants hover) |
| More than zero, up to exactly half speed | Slow flight, DC 10 (**pilot**: exactly half is DC 10) |
| More than half speed | Routine, no roll |
| Landed or flight ended | No check |

## Not in this build

Fly ranks or a Fly skill, the Fly spell and its bonuses, Hover, Wingover and Flyby Attack, winged damage, collision,
wind, falling, enemy flyers, airborne persistence, ceilings and general 3D routing.
