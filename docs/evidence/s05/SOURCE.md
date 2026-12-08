# S05-1 evidence: Wings takeoff on a Call of the Wild stack

## The owner incident (redacted)

The owner ran the alpha (`0.1.0-alpha.1`) on a stack with Unity Mod Manager 0.33.0.0 and game 2.1.7b. Among other mods,
the stack included Call of the Wild `1.14.4c-2.1`. Flight logged its hooks as installed, then refused every Wings takeoff
for two characters:

```text
[KingmakerFlight] <character>: cannot takeoff: no flight source: this character needs active wings to fly.
```

The characters had visible wings and the action bar's "Wings" ability. The log names no buff, component or rejection
branch. The owner's Flight DLL hash is unknown. The alpha's DLL is `3b5786967673e6332c94dce2f1b3e67dc636c57a0c7a627e5e0f0084de2f63d4`.

## Reproduction (before the fix)

Native runs in the disposable, profile-isolated copy on DATA. The product DLL in both runs is byte-identical to the
alpha's (`3b578696…`, built from `677c437`, whose product source equals `bb203a9`).
- **Flight alone:** run `20261208T221827Z-s05-source-diagnose`.
- **Flight with Call of the Wild:** run `20261208T221924Z-s05-source-diagnose`, with the owner's installed
  `CallOfTheWild` `1.14.4c-2.1` folder copied read-only into the copy by `-WithMods CallOfTheWild`:
  - DLL `4ebf8e1e…`;
  - its `settings.json` `24cc3f80…`.

Two party members get Wings as test setup: A gets Red Draconic and B gets Demon. Each Wings ability is granted by its
own feature.

| | Flight alone | Flight + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| Wings buff on the unit | `BuffWingsDraconicRed` / `BuffWingsDemon`: active, not suppressed, the library's own object | Same |
| Component graph | Vanilla: dodge +3 vs melee, DifficultTerrain immunity, Ground buff immunity | The two immunities, then the same two again, `SpellImmunityToSpellDescriptor`, `CallOfTheWild.AddFlying` and `ManeuverImmunity`; the dodge bonus is gone |
| Flight's verdict | Recognized | "component graph differs (missing: ACBonusAgainstAttacks…; unexpected: SpellImmunityToSpellDescriptor, CallOfTheWild.AddFlying, ManeuverImmunity)" |
| Registry | Resolved 14 sources | "Not ready", all 14 rejected for the same reason |
| Takeoff (Wings on) | Accepted, 3 m, landed | Refused: "no flight source: this character needs active wings to fly" |
| Takeoff (Wings off) | Refused, no source | Refused, no source |

So the cause is the first divergence between the two stacks. Call of the Wild's `FixFlying` rewrites every `BuffWings*`
buff: it removes `ACBonusAgainstAttacks` and appends the components of its rewritten `Airborne` feature. Flight required
exactly the vanilla three-component graph. The public source examined is CotW `FixFlying.cs`, blob `6ffba93e`.

Differences from the owner's stack:
- this is DATA's owner installation of Call of the Wild, the same version string, with DATA's settings;
- the other mods in the owner log were not loaded: Bag of Tricks, Gunslinger, Mounted Combat, MiddleDrag and others;
- the characters are the fixture's, with Wings granted as test setup.

## The fix

**Verified graphs.** `FlightSources.Variants` holds the vanilla graph and Call of the Wild 1.14.4c's, matched as an exact
multiset, counts included.

**Structure.** `FlightSources.CallOfTheWildStructure` adds structure to Call of the Wild's graph:
- the buff holds exactly seven components: the two retained immunities first, in order, then the installed `Airborne`
  feature's own five component objects, in order;
- `Airborne` is the game's feature under its GUID, of exact type, with exactly Call of the Wild's five signatures;
- `AddFlying` comes from the assembly the loader loaded for `CallOfTheWild`, compared by reference.

**Identity rules kept.** GUID, name, exact `BlueprintBuff` type, the library's object, active and unsuppressed, and the
exact source instance's lifetime.

**One rule everywhere.** Readiness, the active-source lookup, the per-flight source check and the panel all use the same
rule. Each source is decided on its own.

**Diagnosis.** When a takeoff is refused for want of a source, one log line names each Wings buff and its verdict, or that
there is none, with the state of its Wings toggle.

## After the fix

| Run | Stack | Result |
|---|---|---|
| `20261208T232244Z-s05-source-diagnose` | Flight alone | Passed: both recognized (vanilla graph), measured 3 m, landed; Wings off and wingless refused |
| `20261208T232338Z-s05-source-diagnose` | + Call of the Wild | Passed: "recognized 14 of 14 … (14 Call of the Wild 1.14.4c)"; both recognized, measured 3 m, landed |
| `20261208T232454Z-s05-source-stack` | Flight alone | Passed 13/13 |
| `20261208T232642Z-s05-source-stack` | + Call of the Wild | Passed 13/13 |

Product `29bc5dd` (product code unchanged since `9bb7136`), DLL `fc8cc983…`. Each run checks that exactly Flight, its
harness and the staged mods are loaded, each matching the staging receipt.

`s05-source-stack` checks, on both stacks:
- **Takeoff:** A takes off to a measured 3 m on its Red Wings and holds it through a native move order.
- **Independence:** B takes off and lands while A stays at 3 m. A's flight serial is unchanged.
- **Lookalike:** a Wings buff outside the 14 (`WingsAngel`, `25699a90…`), active, does not start flight.
- **Suppression:** B's own Wings, suppressed by the game's `UnitPartBuffSuppress`, do not start flight, and count again
  once released.
- **Loss:** turning A's Wings off lands A alone (A's own `SourceLost` release). B stays at 3 m.
- **Grease:** spawned between A at 3 m and B grounded. Membership, the engine's spatial answer with Flight's guard, holds B,
  excludes A, and holds A after it lands.
  - With Call of the Wild, B and A are left out of the area's occupants wherever they stand, because the Wings carry a
    Ground spell immunity and Grease is Ground-tagged. That is the immunity's own effect, not Flight's. The check requires
    any occupancy difference to be explained by that immunity, and saves are recorded apart.
- **AC:** measured from a kobold's whole melee weapon attack in native turn-based combat, after A's first turn, so A is
  not flat-footed. Wings on gives +3 over Wings off, the same grounded and at 3 m, so the bonus applies once:
  - vanilla: 21 against 18;
  - Call of the Wild: 21 against 18.
  The bonus comes from the vanilla dodge bonus, or from Call of the Wild's flying bonus. Flight adds none.

## Review

Codex, read-only and confined to the worktree:

| Round | Blocking | Medium | Low | Answered in |
|---|---|---|---|---|
| 1 | 2 | 5 | 4 | `9f14e97` |
| 2 | 0 | 5 | 3 | `9bb7136` |
| 3 | 1 | 4 | 2 | `29bc5dd` |

## Limits

- Only Call of the Wild `1.14.4c-2.1`, with DATA's settings, was staged. The rest of the owner's stack was not.
  Gunslinger 0.0.204 is another lab's mod and is not a Flight dependency.
- Other Call of the Wild versions, or other mods that change the Wings graph, are not recognized unless their graph is
  exactly one of the two.
- The incident characters' own setup was not reproduced (feature source and level).
- The mutagen Wings (`BuffWingsMutagen`) were not exercised.
- Physical input was not used: the takeoffs call the controls' command path directly.
