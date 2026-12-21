# Flight sources and shared spells

## Evidence boundary

The movement checkpoint is `65b3822`. The subsequent lab spell checkpoint is `eb5223b`.
The two have separate offline builds. Neither has a Sprint 15 game run. The older
family branch was preserved. Its last saved provider diagnosis found the area
spell incompatible with a direct-ally check. An area selector is a separate
mechanism. No successful Mass Fly cast was established by that diagnosis.

## Creature survey

The [67 direct Airborne records](AIRBORNE.tsv) are **base game blueprint metadata**.
Encounter status is unknown for every row. The same creature name can occur
under more than one GUID. The optional reader uses the locally available Node
runtime with built-ins only, independent of the mod and its build. Run it from
the repository with the isolated copy's data directory as the sole argument.

```powershell
node scripts/Read-AirborneInventory.cjs $IsolatedKingmakerDataDirectory
```

It checks both asset SHA-256 pins before interpreting the Unity 2018 file layout,
resolves class identities from script metadata and inspects the registered
81,301-object library. Of 2,986 unit blueprints, 67 directly include the exact
`Airborne` feature `70cffb448c132fa409e49156d013b175` in their final fact array.
This matches [Flight's prior native survey](../../FLIGHT-SOURCE.md) at
`20261207T020344Z`. The output was replayed against the checked-in table.
The count does not include inherited facts, later grants or transformations.
The reader rejects a different game build. No engine code runs in this survey.

| Kind | Evidence and scope | Confidence |
|---|---|---|
| Innate trait | 67 direct references. The base feature supplies conditional bonuses. Its presence alone cannot authorize player flight or prove geometric altitude. | High for references |
| Active abilities | 42 of the 67 also list abilities directly. Examples include whirlwind, invisibility and spells. The column lists these to help select test actors. It implies no flight authority. Flight separately supports 14 verified Wings sources. | High for membership |
| Summons | 11 units also have a direct reference from a Summon or ContextActionSpawnMonster record. Spawn references are a separate column, so a unit can have both kinds of evidence. A dash means no reference of these two types found. | Medium for availability, unknown for encounters |
| Spells | [Stage A](../s13/STAGE-A.md) found no listed base flight grant by effect. The provider survey found 222 grant abilities, nine on spell lists. Copies, feature grants and debug jumps stay excluded. | Historical native metadata |
| Transformations | The provider inventory includes Air Elemental Body III and IV, Angelic Aspect and its greater form, Fiery Body and Winds of Vengeance. Their clocks, forms and equipment interactions need separate contracts. | Presence only |
| Visible wings | Creature attachments and animations were not classified as sources. The four named creature wing buffs in the source ledger have mechanics and cannot be counted as purely visual. Any purely visual roster still needs rendered observation. | Unmeasured |

The provider's static registry also names units such as Air Elemental Eidolon.
Its loaded graph can change base facts. There is no current-stack native count.
On each stack run `s13-spell-inventory` with the standard fixture and compare
the supplemental `creatureSurvey` by GUID, including missing or unreadable
facts. It records direct casts, toggles and buffs separately. Retain the
original spell verdict. An unreadable trait or unit list makes the creature
comparison incomplete.

For a later AI pilot, try `CR7_SoulEaterStandart` for melee. Its two claw
references isolate the reach problem. Check route, body clearance and
remaining reach before approaching. End hovering safely or defend on the
ground if no legal target is reachable. For a caster, try `CR14_Ankou` with
its direct Prismatic Spray and Shadow Doubles. Recompute a safe cone with
friendly positions, then hold or defend if there is no legal cast. Neither
recommendation changes the game.

## Mass Fly

The [prior spell inventory](../s13/STAGE-A.json) and a bounded inspection of
Call of the Wild 1.14.4c-2.1 (assembly SHA-256
`4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`)
give the following identities.

| Spell | Ability | Buff | Spellbook and timing |
|---|---|---|---|
| Standalone Fly | `5c121d81ab314118ae6ef78c45a4fd1a` | `eae06c421c3247f0ac74878c44dd27ef` | Wizard 3, minutes per level |
| Standalone Mass Fly experiment | `e0b0e5601bd3402fb2025ba9935c2fb6` | `4b06cfe9f2484ec0973658834ffd4a2c` | Wizard 7, ten minutes per level |
| Provider Fly | `e70ed627e4ea48ceb44bb9c314d99994` | `bc91b41bb7ff4e7b886dc96c171dd5fb` | Wizard 3, 23 lists, minutes per level |
| Provider Mass Fly | `fc8b00640b5d409abce2f12678e9a9ac` | Same provider buff | Wizard 7, 12 lists, ten minutes per level |
| Provider Overland Flight | `3433e2f772c647df9bf0ac09d0a483d9` | Same provider buff | Wizard 5, 25 lists, personal, hours per level |

The provider constructs a close-range spell with a 30-foot ally selector, one
timed buff application and a caster-level duration. No pairwise or headcount
limit was visible on that selector. Verify the loaded selector, actual
recipients, dispel and stacking in play. Leave its mechanics and assets intact.
The [PF1 Mass Fly entry](https://legacy.aonprd.com/advancedplayersguide/spells/fly.html)
sets the standalone target count and spacing. One standard action selects
allies near the chosen close-range point, nearest first, breaking ties by
unit ID. Living, targetable allies with line of sight must be within 9.144 m
of the anchor and one another in three dimensions. Stop at effective caster
level. The radius is a game adaptation. With CL 13 the expected duration is
130 minutes. The name hint uses book level for its estimate. The actual cast
uses effective level. No continuing proximity test applies.

Registration of Mass Fly and permission to use either mass effect require a
dedicated isolated harness request before library load. The ordinary Spell
flight option must still be enabled. This experiment is withheld in normal
play until both movement and genuine casts have been observed. Only the
original standalone Fly and the approved ordinary provider path are offered
to players. **A save that learns a standalone spell depends on the build
that defines it.** Use no owner saves or cross-build experiments outside
a designated writer and reader pair.

The three focused failures on the pre-change build were a buff-only match
and two incorrect cast comparisons. Those are component tests. They do not
establish that a crafted save passed all load checks. The updated decision
checks the ability and buff pair, exact library objects, resolved caster,
recipient and effect identity. The native party graph continues to supply
the cast. The version 1 resume record is unchanged. An expired longer
effect cannot mask a valid shorter one. An existing binding never follows
a new effect solely because their duration, parent or hash agrees.

| Guarded trial | What to inspect | Sprint 15 result |
|---|---|---|
| `s15-mass-baseline-open` on provider with no mass request | Slot cancellation and ordinary baseline recognition using the unmodified product when available | Not run |
| `s15-mass-open` on each stack | Wizard 13 learns, prepares, cancels and spends one slot. Sorcerer 14 learns. Actors take off with their own bar, land and rise again. Timers then shortened for common expiry. | Not run |
| `s15-mass-dispel-open` on each stack | The same setup with targeted dispel and controlled dice. Verify the original effect serial and untouched sibling. | Not run |
| `s15-mass-turn-open` on each stack | B rises on its own turn. A begins a paid landing, receives a targeted injected dispel rule and finishes under protection. B moves on another turn. Compare movement cooldown, remaining time, effect and settlement. | Not run |
| [Four-process shared save chain](../../SAVE-LIFECYCLE.md#sprint-15-restart-trials) | Use the same pair writer for the read and the selective dispel writer. The one-survivor reader must not restore the dispelled recipient. | Not run |
| `s15-mass-formation-open` on each stack | A at 1.50 m and B at 3.50 m reverse with their walking caster. Switch selection, Stop, then send all three to fresh slots. Compare destinations off and on. | Not run |
| Passage, incline and follow behavior on a shared cast | Require actual positions and named refusals on both stacks. The ordinary Fly and Wings formation and the solo Wings passage are separate cases. | Open |
| Compatibility | Verify unrequested defaults, specialization, metamagic, disabled learning, re-enable, late provider, alternate choices, duplicate refusal per book, controller, unloading and real-time fallback | Offline decisions only |

The new observations distinguish injected commands from player input. The
direct height setup in these trials does not validate vertical controls or
turn prices. The provider baseline scenario on a new product with integration
off is a control. A 0.1.4 result requires the old product and its own fresh
receipt.

## Next spell

Overland Flight remains excluded. The provider builds a personal effect with
hours per caster level. Its shared buff gives no independent speed proof.
[PF1 Overland Flight](https://aonprd.com/SpellDisplay.aspx?ItemName=Overland%20Flight)
specifies 40 feet normally or 30 under the armor or load restriction, compared
with [Fly](https://aonprd.com/SpellDisplay.aspx?ItemName=Fly) at 60 or 40.
Measure a real self-cast, a rejected ally cast, speed before and after a load
change and the saved reference on both stacks before considering support.
