# Flight source (Sprint 03, charter M2 part 1)

The question: which installed spell or buff actually grants flight, how it starts and ends, and which rules the current
prototype already meets. Every fact below comes from the installed game: Kingmaker 2.1.7, `Assembly-CSharp`
SHA-256 `3b6450ff…`, MVID `07fa1e4d…`.

The evidence is the read-only native survey `s03-source-survey`.
- Run `20261206T181703Z` scanned 81,301 blueprints and recorded 56 candidate facts, with each fact's fields and
  components in `source-survey.json`. The current receipt, `20261207T013809Z` on `4134c43`, carries those details in
  `runtime-result.json` itself, and its verdict checks:
  - the full 81,301-blueprint scan;
  - the absence of every name ruled out below;
  - the Fly inventory and the Airborne count;
  - every toggle pairing, pinned by ability name and GUID.
- Offline, the game's blueprint asset and its assembly metadata were also inspected.
- Run `20261206T182529Z`, on head `f7dff35` (product DLL `2f256e64…`), passed 7/7. The product resolved all 14
  Wings sources by identity and exact graph. The flyer had no active source.

## Finding: no Fly spell was found by name; the source Flight recognizes is Wings

| Candidate | What the installed game has | Disposition |
|---|---|---|
| Fly spell | No blueprint named Fly, Flight, Flying, Levitate, Overland or Hover. Among every `BlueprintAbility` (receipt `20261207T013809Z`, checked by its verdict; activatable abilities are not part of this inventory), the only ones with Fly in their name are `FlyTest` (a debug ability using the one-shot `AbilityCustomFly` jump) and `FlyTrampleTest`. An offline name search of the blueprint asset agrees | Not found by name. The search is by name: a spell under an unrelated internal name, or one that grants Wings through its actions, would not be found. No evidence of one was seen |
| `UnitCondition`, unit parts, creature flags | No flying, airborne or levitation state | No native carrier |
| `UnitEntityData.FlyHeight` | A shared height used by jumps, pits and Flight | Height, not a source |
| `Airborne` (feature `70cffb44…`, pinned by GUID) | Attack and damage bonuses with conditions; granted directly (`AddFacts`) by 67 creature unit blueprints, a complete scan (no unreadable `AddFacts`; receipt `20261207T013809Z`, count and completeness checked by its verdict) | A creature trait, not a humanoid source |
| `WingsAngel`, `WingsAngelBlack`, `WingsDiabolic`, `WingsMovanicDeva` | Creature wing buffs. All four add `SpellImmunityToSpellDescriptor`, and `WingsDiabolic` also adds `AddConditionImmunity` | Creature wings with a different graph; not recognized |
| **`BuffWings*` (13) + `BuffWingsMutagen`** | The 13 are toggled by `AbilityWings*`, which `FeatureWings*` grant; no activatable ability applies `BuffWingsMutagen` through its own buff slot (indirect grants were not traced), and its grant and removal were not traced | **The flight source Flight recognizes** |
| Gunslinger lab's Wings of Air (`KMG.ElementalRaces.Feats.WingsOfAir.Buff`) | Same three-component graph as the vanilla Wings | Another mod's identity: not a Flight dependency and not recognized |

## The Wings source

**Identity.** Flight recognizes exactly the 14 buffs in `src/KingmakerFlight/Core/FlightSources.cs`, by GUID:
Angel, Demon, Devil, the ten Draconic colours, and the mutagen.
- `FlightSourceRegistry` resolves each GUID once the blueprint library is loaded.
- Each must be a buff with the expected name and exactly this component graph:
  - `ACBonusAgainstAttacks`: +3 Dodge, melee only, simple value, no armor or shield restriction.
  - `AddConditionImmunity`: `DifficultTerrain`.
  - `BuffDescriptorImmunity`: `Ground`, no fact check, no ignore feature.
- A unit's source is a buff on it whose blueprint is one of those canonical objects, and which is active and not
  suppressed.

**Acquisition.**

| Feature | Granted by |
|---|---|
| `FeatureWingsDraconic*` | Draconic bloodline |
| `FeatureWingsAngel` | Feat; requires `AasimarRace` and character level 10 |
| `FeatureWingsAngelSorcerer`, `FeatureWingsDemon`, `FeatureWingsDevil` | Not traced by this survey (it records what each feature adds, not what grants it) |
| `DragonDiscipleFormFeatureWings` | Dragon Disciple; ten `AddFeatureIfHasFact` components |
| `BuffWingsMutagen` | By name, the alchemist's Wings discovery; what grants and ends it was not traced |

- Each feature adds its `AbilityWings*` activatable ability (`AddFacts`).
- Every `AbilityWings*` carries `RestrictionHasFact(BuffWingsMutagen, Not)`, so a toggle can't be switched on while the mutagen buff is present. What happens when the mutagen buff arrives while Wings are already on was not traced.

**Start, end and dispel.** Everything in this section is read from the blueprint fields by this survey, which observes
no play. PR S03-2's native runs played one example, `BuffWingsDraconicRed`:
- it stayed permanent while toggled on;
- toggled off mid-air, it gave a free landing;
- during one isolated Dispel Magic cast, the game removed the exact control buff while the tested Red Wings instance
  survived.

That example establishes neither the duration nor the dispel outcome for the other thirteen sources.

The 13 toggled buffs and the mutagen's differ:
- **Toggled buffs (13):** each is applied by its activatable ability, described below.
- **`BuffWingsMutagen`:** no activatable ability applies it through its own buff slot (the survey reads that slot only;
  indirect grants were not traced); its grant and removal were not traced by this survey (by name it
  belongs to the alchemist's Wings discovery).

**Start (toggled buffs).** The activatable ability has the following settings:
- Group `Wings`.
- `ActivationType Immediately`, so it is toggled with no action cost or animation.
- `IsOnByDefault` and `DeactivateImmediately`.
- None of these: `OnlyInCombat`, `DeactivateIfCombatEnded`, `DeactivateIfOwnerDisabled`, `DeactivateIfOwnerUnconscious`.

Toggling it applies the buff. The buff is marked `IsClassFeature` with `Stacking Replace`, and its wing visual is a
start effect.

**End (toggled buffs, from the fields).**
- The ability applies the buff with no duration of its own, so the buff should last while the ability is on.
- It is a class feature, not a spell effect, so a native dispel is not expected to remove it. This is an expectation
  from the fields; PR 2 played it for Red Wings only (see above).
- It ends when the ability is toggled off (played for Red Wings). Losing the granting feature while the buff is on was not tested; that it ends the buff is the fields' reading only. A buff that is present but flagged as suppressed is not
  an eligible source; what suppression does to the buff otherwise was not traced.

**Rules consequence.** As read from their fields, the PF1 Fly spell rules don't apply to the 13 toggled buffs; the one
played example (Red Wings) is consistent with this, but doesn't establish it for every source:
- no spell duration, so no gradual descent on expiry, and no dispel expected (the fields' reading);
- no Fly-spell speed bonus;
- no Fly skill.

What happens when the source is lost is a separate decision, made in PR 2 and listed below.

## Rules the prototype already meets, and what changes for the source

| Charter rule | Prototype today (Sprint 02, merged) | With the Wings source |
|---|---|---|
| Movement speed comes from the source | Vertical movement costs ground speed (`CurrentSpeedMps`), metre for metre, in turn-based combat | Wings set no fly speed, so ground speed stays |
| Armor and load restrictions | None | Vanilla Wings have none. Wings of Air's armor gate is a different, unrecognized source |
| Vertical movement cost | Charged on the unit's own turn; refused if unaffordable or out of turn | Unchanged |
| Duration and termination | Landing is a player command; automatic landings are free | PR 2: takeoff needs an active source, and losing it releases the unit for free without overwriting another height writer |
| Fly spell: no concentration, gradual descent on expiry or dispel | Not applicable | Not applicable to the 13 toggled Wings as read from their fields (no duration, no spell origin). PR S03-2 played only `BuffWingsDraconicRed`: permanent while toggled on, and that instance survived one isolated Dispel Magic cast that removed the control buff. Neither establishes these properties for all fourteen. The mutagen's grant and lifetime were not traced. A later Fly source would need it |
| Hovering, maneuverability, Fly skill | Not represented | Still not represented: a documented simplification, not a substitute skill |
| Ground hazards | The airborne flyer is excluded from the pinned Grease area (Sprint 01–02, separate from the source) | The Wings graph carries `BuffDescriptorImmunity(Ground)`, immunity to buffs with the `Ground` descriptor, and `AddConditionImmunity(DifficultTerrain)`, whether airborne or not. A Ground-tagged effect that deals damage without applying a buff is outside this evidence |
| Melee defence | Reach by mechanics distance (airborne) | Natively, +3 dodge AC against melee comes from the buff, whatever the altitude |

## Scope

- **Recognized:** the 14 vanilla Wings buffs above.
- **Qualified natively:** only what the PR 2 runs show, for one humanoid. The fixture flyer is a Human Fighter 1 with
  no wings feature, so the test grants it `FeatureWingsDraconicRed` inside the isolated copy as test setup. In
  ordinary play that feature comes from the sources above.
- **Not recognized:** Fly spells from other mods, creature wings, `Airborne` and polymorph shapes. Each would need its
  own identity and qualification.
