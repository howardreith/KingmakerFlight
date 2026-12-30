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
| Unit blueprints scanned | 2,986 | 3,028 (a net 42 more; which blueprints, not reconciled by identity here) |
| Records | 67 (exactly Sprint 15's 67 GUIDs) | 125 |
| With the Airborne trait | 67 | 118 |
| Effect-only (a direct effect the survey lists as a flight grant, no trait, cast or toggle) | 0 | 7 |

Differences, explained: Call of the Wild adds 58 records and removes none. 51 carry the trait it adds: base-game manticores,
wyverns, gargoyles, the adult black dragon (Illthuliak among them) and jabberwocks, which the base game leaves without the trait, and
units such as the arcane eye, mage's sword, spiritual ally and weapon and twilight knife (the trait appears in Call of the Wild's
loaded graph only; which of these are its own blueprints is not established here). 7 are effect-only: the Movanic Devas and Erinyes
devils (Siroket among them) carry a direct effect the survey lists as a flight grant, with no trait, flight cast or toggle; what that
effect does in play is not established. No Flight-alone record is missing on Call of the Wild.

Classification, limited to what the metadata supports (Codex R1-F1): 118 `airborne-trait` (the feature in the final fact array, on
both stacks or on Call of the Wild's graph only, recorded per stack; the base game's feature grants conditional bonuses and proves
neither sustained flight nor height), 7 `effect-only`, 0 `unknown`. The CSV's `direct_abilities` counts every direct ability (not flight
evidence); `flight_casts`, `flight_toggles` and `flight_effects` keep the survey's flight evidence by identity. Every row's existence in play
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
| Both party members on the ground (9.0 m from A at the turn's start) | approached the flyer A and attacked it (one hit); a second attack queued on the ally B | 7.0 m | 1 on A | yes (5.1 s) |
| A at 5 m on granted Wings, B on the ground | switched to B: two attacks, both hits; no attempt on A, no attack refused by Flight | 0.5 m | 2 on B | yes (4.4 s) |
| Flight disabled (A landed) | kept attacking B | 0 m | 2 on B | yes (4.1 s) |

The native AI already chooses a reachable ground target when the flyer is out of its claws' reach; it neither stalls nor wastes the
turn. The lead `CR14_Ankou` is not observed in this draft.

## I3 · shadow decisions (`Core/AerialShadow.cs`, game-free)

A bounded planner, never wired into play, judged by Flight's player rules (Codex R1-F9): an attack is legal when `AttackReach.Refusal`
allows it for the engine's approach radius (the equipped weapon's range plus both corpulences) and the horizontal walk beyond that
radius fits the turn's move; a hypothetical flyer may first change height, priced by Flight's own rates (`FlightRates.Ordinary`); plans
score by the travel they need, last turn's opponent kept on a near tie (half a metre); area attacks are rejected because their
geometry, range and allies in the volume are not verified (R1-F11); ending the turn is the finite fallback.

`AerialShadowTests` replay the **decision snapshots** s27-2 captured at each enemy turn's start (FA `142756Z`; CotW `142934Z`'s start
positions differ by up to about 23 mm, the same choices and travel within 3 cm) directly (R1-F8): the creature's corpulence 0.9, `ClawLarge1d6` range 0.6096 m (approach 2.01 m to a corpulence-0.5
body), 3.048 m/s (9.144 m for one move).

| Turn (snapshot) | Shadow | Game | Rejected by the shadow |
|---|---|---|---|
| Ground: A 9.00 m away on the ground | attack A after 6.99 m | attacked A after 7.06 m | B (7.11 m) |
| High: A at 5.00 m, B 2.41 m away | attack B after 0.40 m | attacked B after 0.49 m | A: refused by the reach rule (5 m counts as 2.5 m; approach 2.01 m) |
| Disabled: A and B both in reach | attack B (kept from last turn) | kept on B, 0 m | A (a tie broken by persistence) |
| Only A at 5 m (illustrative) | end the turn | — | A: unreachable |
| A hypothetical flyer airborne at 0.5 m below A | climb only until the reach rule allows the attack (to 2 x 2.01 m below A's feet), priced by the Wings' rates | — | — |
| The same actor on the ground (Wings, pilot off) | take off to Flight's minimum hover (0.5 m, charged its height as `TryTakeOff` does), climb the rest at the Wings' rate, then the route; never below the minimum hover, never above the 9 m maximum | — | the Fly spell's takeoff and the pilot's costs: refused explicitly as not modeled |

The disabled turn is the one genuine difference a plain nearest-first rule would show: both opponents are in reach, and the game stays
on its previous target; the persistence factor is what reproduces it. A finer native difference: the game's walk ends a few
centimetres past the shadow's (its path's own approach).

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

## Version (Codex R1-F12)

The mission text says keep 0.1.5; the owner released 0.1.6 (#47) after the packet was written and the launch instruction preserves the
existing version and defaults, so this draft keeps 0.1.6. No owner amendment through the controller exists; the conflict is recorded
for the owner.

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
| s27-2 | `99078e73` (checks bound, snapshots) | `s27-observe-open`, FA and CotW | every check passes, verdicts passed; the decision snapshots |
| s27-3 | `9becd972` (phases bound to both participants, the creature's AI and the native carrier height) | `s27-observe-open`, FA and CotW | every check passes, verdicts passed; carrier heights 0 / 5.000 / 0 for A, 0 for B |
| s27-4 | `f6687c97` (the launcher reads the observe27 stage: `Get-ObserveProblems`) | `s27-observe-open`, FA and CotW | every check passes, verdicts passed with the launcher's own stage check; replayed through it, s27-2 and s27-3's records are refused (participant identities missing), s27-4's accepted |
| s27-5 | `b34afe27` (the launcher also reads the Wings source record, explicit fields and travel against positions) | `s27-observe-open`, FA and CotW | verdicts passed with the stricter launcher check |

Offline: `AerialShadowTests` (gate 956/7/119).
