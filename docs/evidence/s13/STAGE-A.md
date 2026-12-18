# Sprint 13 · Stage A results: learn, prepare, cast, and removal tested early

Tested source `5d4cb7c`. The product DLL `2b90cb7b…3d51`, harness `fd85fde2…8249` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 627 behavior tests, 7 build-input checks, 86 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-A.json](STAGE-A.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md).

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released.

Learning, preparing and casting are the game's own operations, driven by the harness rather than physical input:
- the level-up controller's spell selection;
- the spellbook's memorize;
- a rest;
- the cast command `UnitUseAbility`.

The direct buff injection is a negative control only. The harness asks Flight to register its own Fly for the run; the saved option is unchanged and stays off.

## What the spell does on each stack

| | Flight alone | Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| Inventory (`s13-spell-survey`, 13/13) | No other Fly exists. The only flight-named abilities are the debug jumps `FlyTest` and `FlyTrampleTest`, which are excluded. Flight's Fly is on exactly 7 lists at level 3 | Call of the Wild's Fly verified. Flight's Fly registered but not listed: the only level 3 Fly on the Sorcerer/Wizard list is that mod's own. 59 flight-named abilities and buffs recorded |
| Spellbooks on the Sorcerer/Wizard list | Wizard, Sorcerer, Sage, Empyreal, Eldritch Scoundrel | The same, plus Arcanist (both books) and Crossblooded |
| Wizard (`s13-spell-cast`, 13/13) | Level-up at Wizard 5 offers 21 level 3 spells including Fly; chosen. Prepared into one of 2 slots | Same flow, with Call of the Wild's Fly |
| Cancelled cast | Nothing spent or applied | Nothing spent or applied |
| Cast on the main character (no Wings) | One slot spent; effect from the Wizard at CL 5 with 299.1 s left, from a spell, dispellable. Not a flight source in this stage; the target stays on the ground | Same, with Call of the Wild's `FlyBuff` at CL 5 with 299.1 s left |
| Sorcerer | Level-up at Sorcerer 6 offers Fly; self cast spends one of 4 level 3 uses; CL 6, 359.0 s | Same |
| Real Dispel Magic | Removed the exact instance on the first roll | Removed it on the third; 2 failed rolls left it in place |
| Buff added with no cast | Not recognized | Not recognized |

## The early missing-mod experiment

Everyone stays on the ground throughout. The fixture is the pre-learning recovery save and is never written.

In the writer, a Wizard and a Sorcerer learn Fly through level-up. The Wizard prepares it twice. When the bar initializes, the game places Fly on both casters' bars itself. The Wizard casts Fly on the main character and the Sorcerer on itself. Then one new manual save.

| Stack | Writer | Flight present: cold read | Flight removed | Flight returned |
|---|---|---|---|---|
| Flight alone | `20261218T022455Z-s13-learn-write`, 12/12. The archive's party data holds 6 references to Flight's ability and 4 to its buff | `…022548Z-s13-learn-read`, 6/6: every spellbook, slot, use, bar entry and effect (spell, caster, CL, time left) as saved; walks | `…022630Z-s13-learn-absent`, 5/5: **does not load**. Flight's GUIDs do not resolve; the game's `Player.PostLoad` fails and loading ends in a `LoadGameException`; no control; nothing written | The read on the left is the recovery: the unchanged save loads intact with Flight back |
| Call of the Wild | `…022740Z-s13-learn-write`, 12/12. The archive holds only Call of the Wild's GUIDs (6 and 4) | `…022856Z-s13-learn-read`, 6/6, as saved | `…022954Z-s13-learn-absent`, 7/7: **loads, everything as saved**, walks. `…023049Z-s13-learn-absent-write`, 8/8: also saves a new slot | `…023148Z-s13-learn-return`, 6/6: that save loads as saved |

**Reading.** With Flight's own Fly learned, prepared, placed or active, a save needs Flight to load. Returning Flight recovers it unchanged. This is a candidate blocker for ordinary use of Flight's own Fly, so its option stays off by default. On the Call of the Wild stack the spell is that mod's, and removing Flight leaves the save loadable and unchanged. Flight adds no saved reference of its own there, and the later stages keep it so.

## Regressions on the same build (registration off)

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-late-write` | `20261218T023300Z`, 20/20 | `…023432Z`, 20/20 |
| `s03-hover-unload` | `…023349Z`, 6/6 | `…023542Z`, 6/6 |

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T012059Z` survey (CotW), `…021822Z` learn-write, `…023652Z` survey | Game start-up abort: `SteamManager` could not load `steam_api64`, no scenario result | Retried once each |
| `…012918Z`, `…013329Z` spell-cast | The Wizard had no 3rd-level slots: slots were unsized, then the pregen's Intelligence was too low | Harness: size slots as the spellbook window does; set the Wizard body's Intelligence to 16 (test setup) |
| `…013734Z` spell-cast | The dispel was cast 12 times in one frame and not awaited; the injection target returned nothing | Harness: await each dispel; negative control on the main character |
| `…015227Z` learn-write | The recruit's bar was uninitialized | Harness: initialize as selecting does |
| `…020208Z` learn-absent | The Flight-absent load failed (as later confirmed), but the harness missed the game's `LoadGameException` and reported a timeout | Harness: record it and the archive's references |
| `…021334Z` learn-read | **Product defect.** With Flight present, the learned save failed to load: Flight's Fly buff had no effect links and the game's view code dereferenced them | Product `b847dec`: empty links, as the game's own buffs carry; the survey checks them |
| `…021947Z` learn-read | Loaded and matched; the Sprint 12 walk tolerance (5 cm) missed by 11 cm | Harness: an ordinary walk check for these trials |

Not covered in this stage: takeoff, movement and pricing (Stage B), descent on expiry or dispel (Stage C), airborne saves of a spell flyer (Stage D). Extend and other metamagic were not exercised.
