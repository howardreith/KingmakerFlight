# Sprint 13 · Stage A results: learn, prepare, cast, and removal tested early

Tested source `0ba27fc`. The product DLL `c288d92a…`, harness `f3fc9165…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 631 behavior tests, 7 build-input checks, 87 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-A.json](STAGE-A.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md).

This is round 4. R1-F2 and R1-F4 were verified in round 3. This round completes R1-F5 (the restored prepared shortcut's actual usability) and R1-F7 (gate completeness). Every cell was rerun on the corrected source with fresh writers; the earlier rounds' runs are superseded.

**Rounds 5 and 6 (gate only).** The review verified R1-F5 in round 4. Rounds 5 and 6 change only the gate scripts and their fixtures: the product DLL and the harness are byte-identical, so the round 4 runs below stand. The gate now checks:
- the typed load diagnostics against their counts, their 200-line cap and the load's outcome, with the recorded load problem re-derived by the harness's own classification;
- every member's unrelated state, present, meaningful and on the ground;
- the pinned Call of the Wild stack's exact eight spellbooks;
- the absent writer's party after its walk, against the party it loaded;
- the inventory's spellbooks and debug jumps;
- the survey's GUID identities;
- the dispel's grounded result.

Its positive fixtures are these round 4 records themselves, sanitized (`tests/runtime/fixtures/s13`): every logged line, wherever a record repeats it, keeps only its type and its load-relevant words, so no raw engine text is published. Round 5's commit `781e63c` still holds an unreduced copy of those engine lines in a check's data; branch history is never rewritten. Each of them passes the new verdict, and every named omission fails it through `Get-RunVerdict` while all labels still pass.

Every run used the isolated game copy and the fast-start fixture, whose bytes are now pinned for every Sprint 13 scenario. Each run was restored with its lock and reservation released.

Learning, preparing and casting are the game's own operations, driven by the harness rather than physical input:
- the level-up controller's spell selection;
- the spellbook's memorize;
- a rest;
- the cast command `UnitUseAbility`.

The direct buff injection is a negative control only. Flight's own Fly exists only on the lab's request, which the inventory never makes.

## What the library holds before Flight registers anything (`s13-spell-inventory`, 11/11 on each stack)

| | Flight alone | Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| Flight's own Fly | Not requested, off, its GUIDs held by nothing | The same |
| Wings identities (the product's 14 declared buffs) | 14 declared, 14 resolved, 14 recognized; Bull's Strength's buff rejected; 0 found by effect alone | 14 / 14 / 14; ordinary buff rejected; all 14 also found by effect alone (that mod adds its flying component to them) |
| Abilities that grant flight by their effect (AddFlying, the Wings, Airborne) | None listed on any spell list | 222 found by effect, 9 of them on spell lists: `FlyAbility`, `FlyMassAbility`, `OverlandFlightAbility`, `AngelicAspect`, `AngelicAspectGreater`, `ElementalBodyIIIAir`, `ElementalBodyIVAir`, `FieryBody`, `WindsOfVengeanceAbility`. At Sorcerer/Wizard level 3: `FlyAbility` only |
| Spellbooks on the Sorcerer/Wizard list | Wizard, Sorcerer, Sage, Empyreal, Eldritch Scoundrel | The same, plus Arcanist (both books) and Crossblooded |
| Debug jumps `FlyTest`, `FlyTrampleTest` | Present, on no list, excluded | The same |
| Unreadable blueprints | None | None |
| Product's verdict on an existing Fly | Absent (no facts) | Verified: one standard action; its duration's rank config is the caster level as is (`Default:CasterLevel:AsIs`, no minimum or maximum) |
| Flight's spell hooks and text | None before and after the loader's unload; no Fly text in the pack | The same |

The compatibility check now also refuses an existing Fly cast as a swift, move, free or full-round action, and one lasting minutes per another rank. Those refusals are offline negatives.

## What the spell does on each stack

| | Flight alone (lab registration) | Call of the Wild |
|---|---|---|
| Registration (`s13-spell-survey`, 14/14) | Flight's Fly on the Sorcerer/Wizard list at level 3, and nowhere else | That mod's Fly verified; Flight's registered but on no list |
| Hooks | The localization hook only; none after the loader's unload | The same |
| Wizard (`s13-spell-cast`, 13/13) | Level-up at Wizard 5 offers Fly; chosen; one slot prepared (none before the rest, one after) | Same flow, with Call of the Wild's Fly |
| Cancelled cast | Nothing spent or applied | Nothing spent or applied |
| Cast on the main character (no Wings) | The one prepared slot spent (1 → 0); effect from the Wizard on the main character at CL 5, at most 300 s, dispellable; not a flight source in this stage; the target stays on the ground | Same, with that mod's `FlyBuff` |
| Sorcerer | Level-up at Sorcerer 6 offers Fly; self cast spends one level 3 use (4 → 3); CL 6, at most 360 s | Same |
| Real Dispel Magic | Removed the exact instance | Removed the exact instance |
| Buff added with no cast | Not recognized | Not recognized |

The gate reads each measurement, not only the check labels:
- preparation and cancellation;
- the recipient as the main character, the caster, CL and time left;
- slot and use spending, the exact dispel and the lists.

An absent field fails the gate; a present empty one is read as a value.

## The early missing-mod experiment

Everyone stays on the ground throughout. The fast-start fixture is never written by any trial and is the pre-learning recovery save.

In the writer, a Wizard and a Sorcerer learn Fly through level-up. The Wizard prepares it twice. When the bar initializes, the game places Fly on both casters' bars itself. The Wizard casts Fly on the main character and the Sorcerer on itself. Then one new manual save.

Every party member is recorded by identity:
- known spells by GUID per level;
- prepared slots with their availability, and spontaneous uses;
- every shortcut with what it is bound to (the spell, ability, toggle or item blueprint), whether that binding belongs to the character (the slot's unit and the spellbook, caster or owner behind it), and whether it is usable;
- for a prepared spell, the slot the shortcut holds (level, index, available or spent); for every shortcut, the engine's own reading: the uses it offers (`GetResource`, for a prepared spell the available prepared copies) and whether the engine counts it available;
- the Fly effects with their caster, CL, time left, activity and suppression;
- level, hit points, the six ability scores, features, abilities, toggles, equipment and whether the character is on the ground.

The gate checks the writer's own record first. It must hold one Wizard and one Sorcerer with the stack's Fly bound and usable, the Wizard's two prepared slots (one spent), and the two active, unsuppressed effects from the expected casters. The Wizard's shortcut must hold the available copy, with the engine offering one use. Each reader is then compared exactly with that record, and its own party must pass the same check.

**The prepared shortcut after the load.** In every writer and every successful reader on both stacks, the Wizard's Fly shortcut holds `slot 3:0:available`. The engine offers it one use and counts it available. The spent copy (`3:1`) is not the one held, so the surviving use stays reachable through the shortcut after the load.

Every warning, error and exception logged from before the archive is opened until the load ends is recorded with its type. Only lines about blueprints, GUIDs, serialization or the game's load failure bear on the load. A warning counts as an error does. The fixture's own load always logs the same 4 engine warnings and 3 engine errors (asset bundles, fog of war, a particle mesh, lightmaps); these are recorded and bear on nothing.

| Stack | Writer | Flight present: cold read | Flight removed | Flight returned |
|---|---|---|---|---|
| Flight alone | `20261218T051607Z-s13-learn-write`, 12/12. Baseline as above; every shortcut bound. The archive's party data holds 6 references to Flight's ability and 4 to its buff | `…051654Z-s13-learn-read`, 6/6: every member as saved, shortcuts and effect states included; nothing unresolved; no line bearing on the load; walks | `…051730Z-s13-learn-absent`, 5/5: **does not load.** Exactly Flight's two GUIDs are unresolved and nothing else is. The game's load fails with a `NullReferenceException` in `Player.PostLoad`, then a `LoadGameException`, and gives no control. Nothing is written, and the input changed only by the game's load counter (the recorded comparison, consistent with its hashes) | The read on the left is the recovery: the same save, never rewritten, loads with every member as saved in the configuration that wrote it |
| Call of the Wild | `…052310Z-s13-learn-write`, 12/12. The archive holds only that mod's GUIDs (6 and 4) | `…052417Z-s13-learn-read`, 6/6, as saved | `…052513Z-s13-learn-absent`, 7/7: **loads, every member as saved**, nothing unresolved, no line bearing on the load; walks. `…052608Z-s13-learn-absent-write`, 8/8: also saves a new slot | `…052707Z-s13-learn-return`, 6/6: that save loads as saved |

**Reading.** With Flight's own Fly learned, prepared, placed or active, a save needs Flight with the same lab registration to load. That is why it is confined to the lab, and a blocker for ordinary use. On the Call of the Wild stack the spell is that mod's, and removing Flight leaves the save loadable and unchanged. Flight adds no saved reference of its own there, and the later stages keep it so.

## Regressions on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T051828Z`, 20/20 | `…052802Z`, 20/20 |
| `s03-hover-unload` | `…051917Z`, 6/6 | `…052912Z`, 6/6 |

Both unload through the sequence that removes the spell hooks.

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T012059Z`, `…021822Z`, `…023652Z`, `…033133Z`, `…043325Z` | Game start-up abort: `SteamManager` could not load `steam_api64`, no scenario result | Retried once each |
| `…012918Z`, `…013329Z` spell-cast | The Wizard had no 3rd-level slots: slots were unsized, then the pregen's Intelligence was too low | Harness: size slots as the spellbook window does; set the Wizard body's Intelligence to 16 (test setup) |
| `…013734Z` spell-cast | The dispel was not awaited; the injection target returned nothing | Harness |
| `…015227Z` learn-write | The recruit's bar was uninitialized | Harness |
| `…020208Z` learn-absent | The Flight-absent load failed, but the harness missed the game's `LoadGameException` | Harness |
| `…021334Z` learn-read | **Product defect.** With Flight present, the save failed to load: Flight's Fly buff had no effect links | Product `b847dec`: empty links, checked by the survey |
| `…021947Z` learn-read | The Sprint 12 walk tolerance (5 cm) missed by 11 cm | Harness: an ordinary walk check |
| `…033052Z` inventory | **Product and harness defect.** The loader's Harmony throws when asked about a method never patched; Flight's new unload hook check would have thrown in every unload | Product `9e16008`: ask only about patched methods |
| `…042505Z` learn-write | 12/12, but the gate refused it: the first load filter counted the fixture's engine warning ("Mesh … missing read/write flag") as bearing on the load | Harness `fc187bd`: only blueprint, GUID, serialization and load-failure lines count; these engine lines are a recorded negative |

Earlier rounds' passing runs (`5d4cb7c`, `9e16008`, `3183eb4`, `fc187bd`) are superseded by the runs above.

Not covered in this stage: takeoff, movement and pricing (Stage B), the descent on expiry or dispel (Stage C), airborne saves of a spell flyer (Stage D). Extend and other metamagic were not exercised.
