# Sprint 27 · Who should fly and where (research, observation only) · evidence

Draft PR #56 on `claude/flight-s27-creatures`, stacked on Sprint 26's draft (#55, `claude/flight-s26-effects` at `815a03eb`).
No product behaviour changes: no creature's eligibility or behaviour is touched, nothing is registered and no order is given to any
creature. Version 0.1.6 and the defaults unchanged. Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned Call of the Wild 1.14.4c-2.1 (CotW);
receipts in [`RECEIPTS.md`](RECEIPTS.md), sanitized records in [`records/`](records/).

## I1 · census ([`CENSUS.csv`](CENSUS.csv))

Built by deduplicating blueprint GUIDs across the `s13-spell-inventory` creature surveys of both stacks (Sprint 25's refresh, FA
`084909Z`, CotW `084955Z`) and Sprint 15's [`AIRBORNE.tsv`](../s15/AIRBORNE.tsv). The survey reads direct blueprint facts only:
the base game's `Airborne` feature (`70cffb44…`) in a unit's final fact array, and direct flight abilities, casts, toggles and
effects.

| | Flight alone | Call of the Wild |
|---|---|---|
| Unit blueprints scanned | 2,986 | 3,028 (42 more: the provider's own) |
| Records | 67 (exactly Sprint 15's 67 GUIDs) | 125 |
| With the Airborne trait | 67 | 118 |
| Conditional (a flight ability or effect, no trait) | 0 | 7 |

Differences, explained: Call of the Wild adds 58 records and removes none. 51 carry the trait it adds: base-game manticores,
wyverns, gargoyles, the adult black dragon (Illthuliak among them) and jabberwocks, which the base game leaves without the trait, and
its own spell units (arcane eye, mage's sword, spiritual ally and weapon, twilight knife). 7 are conditional: the Movanic Devas and
Erinyes devils (Siroket among them) with a flight ability or effect. No Flight-alone record is missing on Call of the Wild.

Classification, limited to what the metadata supports: 118 `airborne-trait` (the feature, which in the base game grants conditional
bonuses only and proves neither sustained flight nor height), 7 `conditional-magical`, 0 `unknown`. Every row's existence in play
and actual sustained flight are recorded as not established: the census reads metadata, not encounters. Levitation, visual-only
wings, transformations, summon links beyond Sprint 15's spawn column, NPC and companion states and scripted encounters are not
classified in this draft.

## I2 · tactics observed without orders (`s27-observe-open`)

The census lead `CR7_SoulEaterStandart` (Airborne trait on both stacks) spawned as a hostile in the open area and fought on its
own AI in turn-based combat; the harness only ended the party's turns. Measured (s27-1 on `cfa64724`, FA `134501Z`, CotW
`134637Z`, identical on both stacks): Medium, corpulence 0.9, two `ClawLarge1d6`, the Airborne trait, **not held by Flight** (it
walks: the trait does not lift it).

| Situation | Its turn | Moved | Attacks | Ended by itself |
|---|---|---|---|---|
| Both party members on the ground | approached the flyer A and attacked it (one hit); a second attack queued on the ally B | 7.0 m | 1 on A | yes (5.1 s) |
| A at 5 m on granted Wings, B on the ground | switched to B: two attacks, both hits; no attempt on A, no attack refused by Flight | 0.5 m | 2 on B | yes (4.4 s) |
| Flight disabled (A landed) | kept attacking B | 0 m | 2 on B | yes (4.1 s) |

The native AI already chooses a reachable ground target when the flyer is out of its claws' reach; it neither stalls nor wastes the
turn. The lead `CR14_Ankou` is not observed in this draft.

## I3 · shadow decisions (`Core/AerialShadow.cs`, game-free)

A bounded planner, never wired into play: for one turn of a creature it enumerates attacking each opponent after the walk it needs,
climbing or descending first when the creature flies (priced twice the height up, half down, as Flight prices a climb), an area
attack, and ending the turn; it rejects illegal plans with the reason, scores the rest (in reach first, then the shorter move), refuses
an area attack with an ally inside, and ends the turn when nothing is legal. `AerialShadowTests` replay s27-1's two measured situations
and agree with the game's own AI:

| Situation (s27-1) | Chosen | Rejected |
|---|---|---|
| Both on the ground, the creature 7 m from A | attack A after a walk of about 6 m into reach (observed: 7.0 m, attacked A) | attack B (farther), end turn |
| A at 5 m, B on the ground | attack B (observed: switched to B) | attack A: out of reach vertically (5 m) and it cannot fly |
| Only A, at 5 m | end the turn (the finite fallback) | attack A: unreachable |
| Hypothetical flying pilot 1.5 m from below A | climb and attack A (priced within its move) | from 9 m away: end the turn |
| An area attack with an ally beside the target | — | both area plans: an ally inside |

## Ranked plan for Sprint 28 (recommendation, not shipped)

1. **Allowlist candidate:** `CR7_SoulEaterStandart`: repeatable spawn in the open area, non-story, melee only (two claws), the
   Airborne trait on both stacks, and native tactics that already re-target around an unreachable flyer (s27-1). It walks today; an
   opt-in pilot would first let it climb and attack a flyer within its move (the shadow's climb plan), refusing anything else.
2. **Denial list (never piloted without separate proof):** named, story or unique units (Illthuliak, Siroket and its variant, every
   Ankou variant, prologue and dreamscape units, lair bosses), spell and summon units (arcane eye, mage's sword, spiritual ally and
   weapon, twilight knife, summoned manticore and deva), and every conditional-magical record until its flight source is traced.
3. **Reproducible encounter:** `s27-observe-open` (the open area, the lead spawned 9 m away, turn-based on its own AI).
4. **Honest alternate:** if the Soul Eater proves unsuitable (its body or rig), a Call of the Wild wyvern or manticore standard
   variant, which needs its own observation first; `CR14_Ankou` is a caster lead (prismatic spray) and needs the friendly-fire rule
   proven natively before any use.

## Not delivered yet

I1: in-play existence per encounter, the movement profile, attack geometry, rig, indoor limits, triggers, save behaviour, story
dependency and takeover safety per creature, and the remaining source kinds. I2: the Ankou lead, an unreachable-opponent-only case,
an alternative target choice beyond the two, an ally inside a cone, a scripted or summoned exclusion, action completion traced apart
from stalls. I3: replaying a caster's cone, cover and check risk.

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s25-0 (reused) | `2d337de3` | `s13-spell-inventory`, FA and CotW | the creature surveys |
| s27-1 | `cfa64724` | `s27-observe-open`, FA and CotW | every check passes, verdicts passed |

Offline: `AerialShadowTests` (gate 955/7/119).
