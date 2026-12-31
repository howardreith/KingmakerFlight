# Playtest candidate (unreleased) · January 2027

**Verdict: play in isolation only, on the disposable fixture.** Keep the released 0.1.6 for the campaign. The candidate holds ten parked drafts that are not owner-approved, and the party bar is not met: the formation cells below still fail.

This page is for the owner's private practice of the unreleased candidate. It is not a release and nothing here installs anything:
keep the released **0.1.6** for any real play. The candidate is never copied into the live game, the owner's profile or a campaign.

## Which build

| | Installed release and main | This candidate |
|---|---|---|
| Version | 0.1.6 (release merge `9b5cb3c`) | still 0.1.6 in `Info.json` (no version change made) |
| Source | `main` | branch `claude/flight-final`: the stacked drafts #48–#57 (S19–S28, none merged) plus S21's round-3 correction merged back (S22 was branched before it) and these documents |
| Product DLL (this host) | `65371d46…` | `b1dd9255…` (`b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5`), built from `e63cf9a` and unchanged by the later harness-only commits |
| Defaults | all three experimental options off | the same; no new setting |

What a player notices on the candidate is listed in [CONTROLS.md · Which build this page describes](CONTROLS.md#which-build-this-page-describes):
the turn-based spent-approach refusal and approach reasons (S19), flyers really reaching 0.5 m at exits (S20), climbs no longer
cancelled by empty AI interruptions (S21), party heights on uneven ground (S22), Glitterdust sparing a high flyer outside its spread
(S26), and, with **Spell flight** on, Mass Fly and Overland Flight (S24, S25). S23's falling damage is lab-only; S27 and S28 are
research and a lab-only enemy pilot.

## Which toggle does what

| Unity Mod Manager option | Default | Enables |
|---|---|---|
| (none) | – | Wings flight, the height keys, Ctrl aim, low passages, real-time combat, and every candidate change above except the spells |
| Spell flight (experimental) | off | learning and casting Flight's own Fly, Mass Fly and Overland Flight (or recognizing Call of the Wild's); see [FLY-SPELL.md](FLY-SPELL.md) |
| Experimental destination controls (mouse, keyboard and gamepad) | off | destination previews, Page key planning and gamepad aiming |
| Maneuverability pilot (experimental) | off | Fly checks (sharp turns, steep climbs, hovering, slow flight, wing hits), maneuver costs and the combined route price |
| Diagnostic panel | off | an on-screen readout of Flight's state |

Change options only while grounded and out of combat.

## Saves

- A save of a character who learned Flight's **standalone** Fly, Mass Fly or Overland Flight needs Flight installed to load. Keep a save
  from before learning; never remove Flight from such a campaign ([FLY-SPELL.md](FLY-SPELL.md)).
- With the verified Call of the Wild provider, its spells depend on the provider, not on Flight. Removing the provider is not supported.
- Land before saving. Flight refuses a save while anyone is climbing, travelling, descending or landing; a save at rest while hovering
  loads at the same height (both stacks: `s17-save-fight`; Mass Fly: `s15-mass-pair`).
- No valued campaign for experimental learned spells.

## Recovery and disabling

The game's Stop, then End, then disabling Flight in Unity Mod Manager (every flyer lands first): see
[CONTROLS.md · Recovery and disabling](CONTROLS.md#recovery-and-disabling). The last safe setup is the released 0.1.6 package, unchanged.

## Private practice on the disposable fixture

Both sessions run through the guarded lab gate from the candidate's own worktree on the lab machine: an isolated profile, the immutable
fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, the exact candidate build, the owner's inventory checked before and after,
the reservation released. Close other Kingmaker instances first. For the Call of the Wild session add `-WithMods CallOfTheWild`
(the pinned 1.14.4c-2.1). Do not save, quickload, change areas or open the campaign menu during a session.

1. **Movement, about seven minutes** (the throne room; Gallery with default controls, then Aisle with destination controls):

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario r01-world-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
   ```

   First visible frame: a box at the top centre, **Flight lab / Gallery / Default controls / 180 s**, the flyer grounded and selected.
   Rehearsed 31 December 2026 on both stacks: `20261231T014248Z` (Flight alone) and `20261231T015109Z` (Call of the Wild),
   about eight and a half minutes each including loading. Both setups were ready and both ended clear, with the reservation
   released. The harness alone played those sessions: no hands were on the controls, so they show the setup and timers only.
   The first rehearsal failed its setup on both stacks (`20261231T011853Z`, `20261231T011957Z`): the flyer was still at 0.5 m
   when the old fixed wait ended. The setup now waits for the landing; nothing in the product changed.

2. **Combat, five minutes** (Sprint 19's site; the flyer's own first turn, Acid Splash as its auto-use ability, three kobolds on their
   own AI, default controls):

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario s19-practice-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
   ```

   First visible frame: **Flight lab / Turn-based fight / Default controls / 300 s**, the flyer grounded on its own turn.
   Before handing over, the setup takes off once and lands, to prove the Wings carry the flight. On the flyer's first turn
   this costs about 1 m of its movement (12.19 m to 11.19 m), and the standard action stays available. Rehearsed on both
   stacks: `20261231T015948Z` (Flight alone) and `20261231T020632Z` (Call of the Wild), about seven minutes each; ready, the
   five-minute timer and a calm end passed, with the reservation released. The first rehearsal (`20261231T012119Z`,
   `20261231T012758Z`) failed only the flight-source check, for lack of that take-off.

A passing receipt certifies the setup, the timer and a calm end only; what the hands and eyes find is the owner's judgement.

### Ten minutes

| Minutes | Session | Try | Expected |
|---|---|---|---|
| 0–2 | Movement · Gallery | Page Up for a low hover; a normal click; hold Ctrl and move the mouse up and down; wheel zoom; click elsewhere to change course | rises to 0.5 m; level travel; the green height guide follows the mouse, the wheel only zooms; one order per click |
| 2–4 | Combat | click a kobold out of reach (Acid Splash auto-use); a second affordable move; End the turn | the approach casts, or says why not; a spent move action refuses an approach that would need the standard action's movement and keeps the standard action; the kobolds finish their turns |
| 4–6 | Combat | Page Up to 2–3 m next to a kobold; let it attack | the melee attack beyond vertical reach is refused at once ("target is beyond vertical reach"); a ranged cast still connects |
| 6–8 | Movement · Aisle | destination controls on: a long flight, redirect before arrival, land with End and walk away | a revised price when it changes; one landing; the walk is the game's |
| 8–10 | either | the most obvious flaw | write it down with the time on the timer |

Real controller delivery, the low doorway, a scripted scene and the spells (Spell flight on) are not in these two sessions; their
lab records are in the coverage below.

## Coverage on this candidate

Battery `final-k2` on the candidate source `e63cf9a` (product DLL `b1dd9255…` on this host), 30 December 2026, every run through the
guarded gate with the reservation released and no leak. **Pass** is the run's scripted verdict; **cells** names the failing cells of a
failed verdict. Rows marked `final-1` ran on the stack tip `94a3790` before S21's correction was merged back (DLL `91763a42…`); they were
not repeated because nothing they exercise changed in the merge.

| Journey | What a player would recognize | Scenario | Flight alone | With Call of the Wild |
|---|---|---|---|---|
| Start and finish | take off, height keys, Ctrl aim, travel, land, walk away | `s15-direct-open` | pass | pass |
| | the floor guard under a hover | `r01-floor-guard` | pass | pass |
| | real-time play, also with Fly | `s16-realtime-open`, `s16-realtime-spell-open` | pass, pass | pass, pass |
| Combat | turn-based approach, refusal and reasons | `s19-combat-open` | cells: obstructed target, one spent pair (never shown at the site) | the same |
| | real-time approach and auto-use | `s19-combat-rt-open` | pass | pass |
| | the next legal move after an approach | `s19-next-open` | pass | pass |
| | threat with height in both directions | `s19-height-open` | pass | pass |
| | Fly-boundary approaches (`final-1`) | `s19-combat-spell-open` | cells: boundary pursuit and stop, obstructed, spent (unshown) | the same |
| Rules (Maneuverability pilot on) | Fly checks on steep climbs with mouse and keys; the controller cell | `s18-climb-checks-open` | cell: controller (no controller input in the lab) | the same |
| | a wing hit | `s16-winghit-open` | pass | pass |
| Input | gamepad mode traces | `s04-gamepad-open` | pass | pass |
| | a direct order reversed on the owner's walk | `s18-walk-owner-open` | cells: descent reversal in time and late (blocked since S18) | the same |
| | party heights and formation slots | `s22-formation-open` | cells: on-side, Stop one (Replace one passed; `final-3` showed Take intermittent) | cells: on-side, Stop one, Replace one |
| | S18 formation (`final-1`) | `s18-formation-open` | cells: the off/on pair | the same |
| Environment | the tavern doorway and the arch, exits | `s20-passage` | pass | pass |
| | leaving by the game's exit with flyers | `s16-gather-open` | every cell passes; verdict failed by the lab's world-map teardown observation | the same |
| | an indoor room and arch | `s16-indoor` | cell: the arch turn (unshown) | the same |
| | the controller passage (`final-1`) | `s17-pad-passage` | failed, blocked after two attempts since S17 | the same |
| | Glitterdust and a high flyer | `s26-dust-open` | pass | pass |
| | falling damage (lab-only) | `s23-fall-open` | pass | pass |
| Continuity | Fly's descent when it ends | `s13-fly-descent-open` | pass | pass |
| | empty AI interruptions and climbs | `s21-interrupt-open` | cells: the two brain-off cells (unshown); first launch gave no result and was relaunched once | cells: the same two |
| | Flight disabled in a fight | `s17-disable-open` | pass | pass |
| | a hovering save, a fresh reader process | `s17-save-fight` writer → reader | pass → pass | pass → pass |
| | Mass Fly save, fresh reader | `s15-mass-pair` writer → reader | pass → pass | pass → pass |
| Spells (Spell flight on) | Mass Fly on ordinary members | `s24-mass-ordinary-open` | pass | pass |
| | Overland Flight | `s25-overland-open` | pass | pass |
| Performance | Flight's own cost and the frame time over 10 s grounded idle, hovering idle and flying; no repeated route work while hovering | `s17-cost-open` | pass | pass |

Never run on the candidate: real controller delivery, a scripted cutscene in a campaign, Feather Fall, the owner's own hands on any of
it, and every row of the S27 research and the S28 lab pilot outside their own drafts.

## Retained failures and open cells

None of these is new on the candidate: each failed the same way before the battery, and each first failure is kept in its sprint's
evidence. No tolerance was loosened and no run was repeated to turn a cell green.

- **Direct reversal on the owner's walk** (`s18-walk-owner-open`, both stacks): the descent reversal in time and late. Blocked since S18;
  the S18 evidence's "Carried forward, unresolved" list holds the first failure.
- **Controller climb check** (`s18-climb-checks-open`, both stacks): the lab cannot deliver controller input, so the controller cell never
  ran. Mouse and keys pass.
- **Controller passage** (`s17-pad-passage`, both stacks, `final-1`): identical to S17 Review 14's runs; blocked after two attempts.
- **Turn-based approach cells never shown at the site** (`s19-combat-open`, `s19-combat-spell-open`, both stacks): an obstructed target,
  one spent-movement pair, and the Fly-boundary pursuit and stop. The site offers no such geometry, so these cells are open, not passed.
- **Arch turn indoors** (`s16-indoor`, both stacks): the arch turn is not shown.
- **Brain-off interruptions** (`s21-interrupt-open`, both stacks): the two cells with the flyer's AI off are not shown; the brain-on
  cells S21 repaired pass.
- **Party formation** (`s22-formation-open`): on-side and Stop one fail on both stacks, Replace one on Call of the Wild; Take is an
  intermittent on Flight alone (one failure in two attempts in `final-3`, first failure kept). S18's off/on formation pair also fails
  (`final-1`).
- **Missing touchdown** (`s15-direct-open` with Call of the Wild, `final-1` only): the historic intermittent of S16 and S17; it passed in
  `final-k2`.
- **Lab cleanup after leaving an area** (`s16-gather-open`): every gameplay cell passes, but the harness's teardown observation throws
  on the world map, so the verdict is failed (S20's record).
- **Arch fight turn loss** (S20, Vordakai's arch): the first one or two turn-based fights after loading at the arch lose the flyer's turn;
  the cause is open.

The parked drafts' own open findings (S19–S28, each with an owner decision recorded on its draft) are not repeated here; their review
pages list them.

## Not supported

- Any unit outside the controllable party (enemies, summons and charmed units are never flown; the lab pilot of S28 is harness-only).
- Falling damage (lab-only), Feather Fall, cover from height, reach weapons and touch spells at height.
- The candidate in a valued campaign, or the experimental learned spells in one.
