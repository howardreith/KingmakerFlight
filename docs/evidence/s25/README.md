# Sprint 25 · Overland Flight · evidence

Draft PR #54 on `claude/flight-s25-overland`, stacked on Sprint 24's draft (#53, `claude/flight-s24-mass-fly` at `2d337de3`).
Version 0.1.6 and the defaults unchanged: spell flight, experimental destinations and maneuverability stay off by default. Native
runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned
Call of the Wild 1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in
[`RECEIPTS.md`](RECEIPTS.md). Sanitized per-run records are in [`records/`](records/). Inputs are the game's own level-up, an
injected `UnitUseAbility` cast on the caster and the caster's Fly bar clicks through the slot's own click; physical input is not
tested.

## The provider's spell first (G2's refresh)

`s13-spell-inventory` on Sprint 24's head (s25-0, FA `084909Z`, CotW `084955Z`, both passing) records Call of the Wild's
`OverlandFlightAbility` (`3433e2f7…`) applying the shared `FlyBuff` (`bc91b41b…`) to its target (not to the caster by a separate
route), not permanent, duration rate Hours, on 25 lists at level 5 (the Wizard's among them), alongside its Fly (23 lists at
level 3) and Mass Fly (12 lists at level 7) on the same buff. A buff identity alone therefore cannot tell the three apart: Flight
binds each flight to the casting ability and the exact effect instance (unchanged since Sprint 13).

## G1 · Overland Flight

| File | Change |
|---|---|
| `Core/SpellSources.cs` | `FlightOverland` (project-owned GUIDs `b1bb9cc0…` / `a92f7595…`, level 5) and `CallOfTheWildOverland` (`3433e2f7…` on the shared buff); `IsOverland`; `OverlandFlight`: 40 feet per move or 30 in medium or heavy armor or load, an hour per caster level, and the graph check (personal, the caster alone, the Fly effect shape at level 5 with hours per level); `FlyGraphFacts.PersonalRange`. |
| `Native/OverlandSpell.cs` (new) | Resolved like Mass Fly under the same ordinary gating: a verified provider takes precedence for new choices and is recognized under the existing admission; without one, Flight registers its own personal Overland Flight and puts it on the eligible fifth-level lists only while the Spell flight option is on and Flight is active. |
| `Native/FlySpell.cs` | The Overland variant of registration (hours per level, personal range, self only, the self cast animation); resolution and re-offer beside Mass Fly; the cast-source recognition of both Overland pairs. |
| `Native/FlightApi.cs` | A flyer on Overland Flight moves at its own speed; lab readouts of its status, identity and a flyer's spell speed. |

Offline: `OverlandFlightTests` (identities distinct from Fly and Mass Fly on the shared buff; 40/30 feet; an hour per level; only a
personal, self-only, hours-per-level level-5 graph qualifies, and the provider's must carry its `AddFlying`), and the two older
tests that assumed Overland was unsupported now name an ability no source owns instead.

### `s25-overland-open` (no lab request)

| Cell | FA (s25-1 `090839Z`) | CotW (s25-1 `091243Z`) |
|---|---|---|
| The stack's one Overland Flight | Flight's own (`b1bb9cc0…`), personal, self only, "standalone graph verified" | the provider's (`3433e2f7…`), personal, self only, "provider graph verified" |
| Option off | Wizard 5 row: own 0, provider 0; not admitted; "definitions only" | own 0, provider 1 (its own spell); not admitted |
| Option on | own 1, provider 0; admitted | own 0, provider 1; admitted |
| A Wizard 9 learns it (level-up selection) | learned at level 5 | the same |
| An ally cannot be chosen | ally not targetable, the caster targetable | the same |
| One cast on the caster | Success, one slot (1 to 0), 32 399 s (nine hours) at caster level 9 on the caster alone; recognized; its own Fly command | the same (32 399 s) |
| Takeoff on its own command | 0.5 m, 4.064 m/s (40 feet per move) | the same |
| Landing on its own command | landed, the spell goes on | the same |

Both runs pass with guarded verdicts passed; the Fly spell's real-time regression `s16-realtime-spell-open` passes on both stacks
in the same block (FA `090957Z`, CotW `091418Z`).

s25-2 (`b1ec2d20`; FA `093518Z`, CotW `093636Z`, both passing with verdicts passed) adds three cells:

| Cell | FA | CotW |
|---|---|---|
| A Sorcerer 10 learns it (level-up selection) | learned at level 5, caster level 10 | the same |
| In medium armour (`BreastplateStandard`) | takes off; 3.048 m/s (30 feet per move) | the same |
| A targeted Dispel Magic at 3 m (forced d20: 1 fails, 20 succeeds) | the first cast fails and the flight holds; the second dispels: the protected descent from 3.00 m lands the caster in 0.989 game seconds (expected 0.984), uninjured (HP change 0), the effect gone | the same (0.987 s) |

## Round 1 corrections (Codex)

| Finding | Correction |
|---|---|
| R1-F1 | Flight's own Overland Flight definitions are registered before any provider decision (as Mass Fly's), so a save that learned it still loads with a provider installed or the option off; offering and admission are decided separately. |
| R1-F2 | `FlySelection`'s per-book duplicate guard (choice filtering, the pre-spend check, desktop and gamepad) covers the Overland pair. |
| R1-F3 | One source-aware rule (`FlightApi.SpellSpeedFeet`) for the takeoff quote, the grounded and airborne speed, the profile and the readout; the profile gives Overland Flight average maneuverability and its own speed, load and duration texts (PF1: "as fly, except 40 feet, or 30, with average maneuverability"). |
| R1-F4 | `FlySpellRules.PersonalHolds`: an Overland Flight effect carries only its own caster, live and on resume (offline negative control: a W-to-A Overland cast refused, Fly from another caster still eligible). |
| R1-F5 | The scenario records the caster grounded right after casting, the cast's effect instance, that same instance bound in flight and present after landing, the engine's own speed reading and the command outcomes; `Get-OverlandProblems` validates the whole `overland25` stage per stack, with PowerShell replay tests rejecting each contradiction. |
| R1-F6 | The Sorcerer learns with the option off to level 10 (Flight's own spell not offered on Flight alone; the provider's is its own) and gains level 11 after re-enabling it. |

Also: the Fly command's hint names the spell it flies on (Fly, Mass Fly, Overland Flight); before, an Overland caster's hint said
"on the Fly spell".

s25-3 (`cf94251a`; FA `100804Z`, CotW `101341Z`) passes with verdicts passed, the stage validator included: the effect instance
1 cast, bound in flight and present after landing; grounded right after the cast; Flight's speed and the engine's own reading both
4.064 m/s; the Sorcerer: not known after levelling with the option off on Flight alone, known with it off on Call of the Wild (the
provider's spell), known at level 5 after re-enabling (level 11) on both. The Fly spell's real-time regression and the Mass Fly
ordinary rehearsal pass on both stacks in the same block (FA `100923Z`, `101207Z`; CotW `101520Z`, `101825Z`).

## Not delivered yet

G1: the maneuverability and caster-level modifier under the pilot measured natively, a load change in flight, duration through rest, travel and an indoor transition, cold resume and the natural end,
the acquisition cases (option off and re-enable, a second book, standalone learned then provider added, provider-only learner,
duplicate refusal, recast after rest, existing two-ID books), the pre-learning recovery point and reinstallation. G2: the full
catalogue reconciliation. G3: the next spell families.

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s25-0 | `2d337de3` (S24 head) | `s13-spell-inventory`, FA and CotW | passes on both stacks |
| s25-1 | `363bfef2` | `s25-overland-open`, `s16-realtime-spell-open`, FA and CotW | every run passes, verdicts passed |
| s25-2 | `b1ec2d20` (Sorcerer, armour, dispel cells) | `s25-overland-open`, FA and CotW | every check passes, verdicts passed |
| s25-3 | `cf94251a` (round 1 corrections) | `s25-overland-open`, `s16-realtime-spell-open`, `s24-mass-ordinary-open`, FA and CotW | every run passes, verdicts passed |
