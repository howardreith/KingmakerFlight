# Sprint 13 · Stage A results: learn, prepare, cast, and removal tested early

Tested source `9e16008`. The product DLL `b0c7fd6d…`, harness `ef730cec…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 630 behavior tests, 7 build-input checks, 87 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-A.json](STAGE-A.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md).

This is round 2, which corrects Codex's R1-F1..F8. Every cell was rerun on the corrected source with fresh writers; round 1's runs are superseded.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released.

Learning, preparing and casting are the game's own operations, driven by the harness rather than physical input:
- the level-up controller's spell selection;
- the spellbook's memorize;
- a rest;
- the cast command `UnitUseAbility`.

The direct buff injection is a negative control only. Flight's own Fly exists only on the lab's request, which the inventory never makes.

## What the library holds before Flight registers anything (`s13-spell-inventory`, 10/10 on each stack)

| | Flight alone | Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| Flight's own Fly | Not requested, off, its GUIDs held by nothing | The same |
| Abilities that grant flight by their effect (AddFlying, Wings, Airborne) | None listed on any spell list | 222 found by effect, 9 of them on spell lists: `FlyAbility`, `FlyMassAbility`, `OverlandFlightAbility`, `AngelicAspect`, `AngelicAspectGreater`, `ElementalBodyIIIAir`, `ElementalBodyIVAir`, `FieryBody`, `WindsOfVengeanceAbility`. At Sorcerer/Wizard level 3: `FlyAbility` only |
| Spellbooks on the Sorcerer/Wizard list | Wizard, Sorcerer, Sage, Empyreal, Eldritch Scoundrel | The same, plus Arcanist (both books) and Crossblooded |
| Debug jumps `FlyTest`, `FlyTrampleTest` | Present, on no list, excluded | The same |
| Unreadable blueprints | None | None |
| Product's verdict on an existing Fly | Absent | Verified |
| Flight's spell hooks and text | None before and after the loader's unload; no Fly text in the pack | The same |

## What the spell does on each stack

| | Flight alone (lab registration) | Call of the Wild |
|---|---|---|
| Registration (`s13-spell-survey`, 14/14) | Flight's Fly on the Sorcerer/Wizard list at level 3, and nowhere else | That mod's Fly verified; Flight's registered but on no list |
| Hooks | The localization hook only; none after the loader's unload | The same |
| Wizard (`s13-spell-cast`, 13/13) | Level-up at Wizard 5 offers 21 level 3 spells including Fly; chosen; prepared | Same flow, with Call of the Wild's Fly |
| Cancelled cast | Nothing spent or applied | Nothing spent or applied |
| Cast on the main character (no Wings) | One slot spent; effect from the Wizard on the main character at CL 5, at most 300 s, dispellable; not a flight source in this stage; the target stays on the ground | Same, with that mod's `FlyBuff` |
| Sorcerer | Level-up at Sorcerer 6 offers Fly; self cast spends one level 3 use; CL 6, at most 360 s | Same |
| Real Dispel Magic | Removed the exact instance | Removed the exact instance |
| Buff added with no cast | Not recognized | Not recognized |

The verdicts read each measurement, not only the check labels: caster and recipient identities, CL, time left, the owner of the spell, the exact dispel and the lists.

## The early missing-mod experiment

Everyone stays on the ground throughout. The fast-start fixture is never written by any trial and is the pre-learning recovery save.

In the writer, a Wizard and a Sorcerer learn Fly through level-up. The Wizard prepares it twice. When the bar initializes, the game places Fly on both casters' bars itself. The Wizard casts Fly on the main character and the Sorcerer on itself. Then one new manual save.

Every party member is recorded by identity:
- known spells by GUID per level;
- prepared slots with their availability, and spontaneous uses;
- bar entries with their slot type, spell and usability from their spellbook;
- the Fly effects;
- level, hit points, the six ability scores, features, abilities, toggles, equipment and whether the character is on the ground.

Each reader compares every member exactly with the writer's own record.

| Stack | Writer | Flight present: cold read | Flight removed | Flight returned |
|---|---|---|---|---|
| Flight alone | `20261218T033726Z-s13-learn-write`, 12/12. The archive's party data holds 6 references to Flight's ability and 4 to its buff | `…033815Z-s13-learn-read`, 6/6: every member as saved; no GUID unresolved; no load warning; walks | `…033854Z-s13-learn-absent`, 5/5: **does not load.** Exactly Flight's two GUIDs are unresolved and nothing else is. The game's load ends in a `LoadGameException` with no control. Nothing is written, and the input changed only by the game's load counter | The read on the left is the recovery: the same save, never rewritten, loads with every member as saved in the configuration that wrote it |
| Call of the Wild | `…034454Z-s13-learn-write`, 12/12. The archive holds only that mod's GUIDs (6 and 4) | `…034606Z-s13-learn-read`, 6/6, as saved | `…034702Z-s13-learn-absent`, 7/7: **loads, every member as saved**, nothing unresolved, no warning; walks. `…034800Z-s13-learn-absent-write`, 8/8: also saves a new slot | `…034904Z-s13-learn-return`, 6/6: that save loads as saved |

**Reading.** With Flight's own Fly learned, prepared, placed or active, a save needs Flight with the same lab registration to load. That is why it is confined to the lab, and a blocker for ordinary use. On the Call of the Wild stack the spell is that mod's, and removing Flight leaves the save loadable and unchanged. Flight adds no saved reference of its own there, and the later stages keep it so.

## Regressions on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T033954Z`, 20/20 | `…035005Z`, 20/20 |
| `s03-hover-unload` | `…034047Z`, 6/6 | `…035118Z`, 6/6 |

Both unload through the sequence that now removes the spell hooks.

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T012059Z`, `…021822Z`, `…023652Z`, `…033133Z` | Game start-up abort: `SteamManager` could not load `steam_api64`, no scenario result | Retried once each |
| `…012918Z`, `…013329Z` spell-cast | The Wizard had no 3rd-level slots: slots were unsized, then the pregen's Intelligence was too low | Harness: size slots as the spellbook window does; set the Wizard body's Intelligence to 16 (test setup) |
| `…013734Z` spell-cast | The dispel was not awaited; the injection target returned nothing | Harness |
| `…015227Z` learn-write | The recruit's bar was uninitialized | Harness |
| `…020208Z` learn-absent | The Flight-absent load failed, but the harness missed the game's `LoadGameException` | Harness |
| `…021334Z` learn-read | **Product defect.** With Flight present, the save failed to load: Flight's Fly buff had no effect links | Product `b847dec`: empty links, checked by the survey |
| `…021947Z` learn-read | The Sprint 12 walk tolerance (5 cm) missed by 11 cm | Harness: an ordinary walk check |
| `…033052Z` inventory | **Product and harness defect.** The loader's Harmony throws when asked about a method never patched; Flight's new unload hook check would have thrown in every unload | Product `9e16008`: ask only about patched methods |

Round 1's passing runs (`5d4cb7c`) are superseded by the runs above.

Not covered in this stage: takeoff, movement and pricing (Stage B), the descent on expiry or dispel (Stage C), airborne saves of a spell flyer (Stage D). Extend and other metamagic were not exercised.
