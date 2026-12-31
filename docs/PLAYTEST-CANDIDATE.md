# Playtest candidate (unreleased) · January 2027

**Verdict: play in isolation only, on the disposable fixture. The composite is not a qualified selection.** Keep the released
**0.1.6** as the fallback, on a disposable profile as its own release notes prescribe; no build of Flight is for a valued
campaign. The candidate stacks ten drafts that the owner has not approved (S19–S28, each parked), plus S21's own
later corrections, which Codex had not reviewed before this draft. The charter's party bar is not met: formation cells still fail
on both stacks. Nothing here installs anything. The candidate is never copied into the live game, the owner's profile or a campaign.

## Which build

| | Installed release and main | This candidate |
|---|---|---|
| Version | 0.1.6 (release merge `9b5cb3c`, tag `v0.1.6`) | `Info.json` also says 0.1.6: see [the version conflict](#owner-decisions) |
| Source | `main` | branch `claude/flight-final` (draft #58): the stacked drafts #48–#57 with S21's head merged back, then FINAL's corrections; see [evidence/final](evidence/final/README.md#k1--source) |
| Product DLL (this host) | `65371d46…` | `f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7` |
| Defaults | all four options off | the same; no new setting |

What a player notices on the candidate is listed in [CONTROLS.md · Which build this page describes](CONTROLS.md#which-build-this-page-describes):
- **S19:** the turn-based spent-approach refusal, and the reasons an approach gives.
- **S20:** flyers really reaching 0.5 m at exits.
- **S21:** climbs no longer cancelled by empty AI interruptions.
- **S22:** party heights on uneven ground.
- **S26:** Glitterdust sparing a high flyer outside its spread.
- **S24, S25:** with **Spell flight** on, Mass Fly and Overland Flight.

S23's falling damage is lab-only. S27 and S28 are research and a lab-only enemy pilot. FINAL adds three corrections to S21's merged
code:
- an empty AI interruption no longer cancels a climb confirmation waiting for its second press or shown on the panel;
- the game's cutscene control lock is recognised when its scheduled interruption runs;
- a mouse press held on the panel's Land or Confirm is no longer voided by an empty AI interruption.

## Owner decisions

- **Integration.** No predecessor draft is owner-approved, and S21's merged head carries two round-3 commits Codex never reviewed
  before FINAL (`d5df8460`, `24bbb265`). This draft's review is the first independent review of that code; its round 1 found the
  confirmation regression fixed here. Whether a composite of parked drafts may be integrated at all is the owner's decision. Until
  then the fallback is the released 0.1.6.
- **Version.** The mission text says to keep version 0.1.5. The owner released 0.1.6 on 29 December and, in the launch instruction
  for this window, asked that the existing version be preserved. The candidate therefore keeps 0.1.6. This leaves two different
  products both reporting 0.1.6, which matters for saves: see below. The owner should give the candidate its own version number
  before it is ever installed anywhere. Version compliance is not claimed here.

## Which toggle does what

| Unity Mod Manager option | Default | Enables |
|---|---|---|
| (none) | – | Wings flight, the height keys, Ctrl aim, low passages, real-time combat, and every candidate change above except the spells |
| Spell flight (experimental) | off | learning and casting Flight's own Fly, Mass Fly and Overland Flight (or recognizing Call of the Wild's); see [FLY-SPELL.md](FLY-SPELL.md) |
| Experimental destination controls (mouse, keyboard and gamepad) | off | destination previews, Page key planning and gamepad aiming |
| Maneuverability pilot (experimental) | off | Fly checks (sharp turns, steep climbs, hovering, slow flight, wing hits), maneuver costs and the combined route price |
| Diagnostic panel | off | an on-screen readout of Flight's state, with its planned-climb buttons |

Change options only while grounded and out of combat.

## Saves

- **Learned standalone spells need their defining build.** A save of a character who learned Flight's standalone Fly, Mass Fly or
  Overland Flight needs Flight installed to load, with the definitions that save uses. Mass Fly and Overland Flight exist only on
  this candidate. A save that learned them cannot be rolled back to the released 0.1.6 just because both say 0.1.6: it fails to
  load there. Keep a save from before learning, and never remove Flight from such a campaign ([FLY-SPELL.md](FLY-SPELL.md)).
- **With the Call of the Wild provider,** its spells depend on the provider, not on Flight. Removing the provider is not supported.
- **Flight refuses a save whenever a flyer it holds is not safely settled** (`FlightPersistence`, `SAVE-LIFECYCLE.md`), and says
  "Stop on clear ground and land before saving"; the refused save writes nothing and the earlier slot stays. Representative
  conditions: a flyer climbing, travelling, descending or landing; a flight order or leg still unfinished; a landing that could not
  complete safely where the flyer is; uncertain support or ownership; a flight source that is missing or has run out; a pending
  release or placement. Stationary flyers can be refused too. Only the four motion refusals were run (`s17-save-motion-write`).
- **With nobody held in the air, Flight leaves the save to the game.** A character walking on the ground, including the walk
  through a low passage after its landing, then saves as an ordinary grounded character (`s20-save-walk`, writer and fresh
  reader). If another party member is still held in the air, that flyer's state decides, as above. During a fight the game itself
  refuses saves.
- **A resting hover may load grounded.** A save at rest while hovering loads at the saved height only when the flight source is
  still present and valid and the placement checks pass on load. Otherwise the character loads grounded, where the game placed it.
  The lab records are in the coverage table.
- **No valued campaign** for the candidate or for the experimental learned spells.

## Recovery and disabling

The game's Stop, then End, then disabling Flight in Unity Mod Manager (every flyer lands first): see
[CONTROLS.md · Recovery and disabling](CONTROLS.md#recovery-and-disabling).
- Disabling clears queued wing-hit landings and a failed maneuver's lockout carried across a switch of combat mode.
- A maneuver that failed in the current turn stays failed for that turn: disabling and enabling again gives it no new roll.
- The last safe setup is the released 0.1.6 package, unchanged.

## Private practice on the disposable fixture

Each session is one guarded lab run on the lab machine, never the owner's installation:
- an isolated profile and the immutable fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (SHA-256 `4735a069…f4d7`);
- the exact candidate build;
- the owner's protected inventory checked before and after, and the reservation released.

Close every other Kingmaker instance and Unity Mod Manager first. Do not save, quickload, change areas or open the campaign menu
during a session.

**The guarded sequence.** Run it from a clean checkout of `claude/flight-final` at `e1ee6e88` (all three practices are in it, with the round-3 product). Stop
at the first step that does not pass, and never accept a new baseline (`-OwnerSnapshot` is the owner's decision alone).

```powershell
git checkout --detach e1ee6e88                          # then `git status --porcelain` must print nothing
$logs = New-Item -ItemType Directory -Force ..\flight-practice-logs    # outside the checkout: it stays clean and unscanned
$gate = Join-Path $logs 'gate-e1ee6e8.txt'              # the name the preflight requires: gate-<first 7 characters of the commit>.txt
# The exact-commit gate:
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test.ps1 *> $gate   # must end "Gate passed."
git status --porcelain                                  # must still print nothing
# The protected no-launch preflight, for each session and each stack: each must end "WhatIf PASS".
foreach ($s in 'r01-world-practice', 's19-practice-open') {
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Test-NativePreflight.ps1 -Scenario $s -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -GateLog $gate -WhatIf
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Test-NativePreflight.ps1 -Scenario $s -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -GateLog $gate -WithMods CallOfTheWild -WhatIf
}
# Then one session at a time (add -WithMods CallOfTheWild for the Call of the Wild stack):
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario r01-world-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario s19-practice-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
```

**Identities to compare.** On any mismatch, stop. Each preflight prints the first three (its `Source PASS <commit>` and
`Package PASS product=… harness=… manifest=…` lines); each run's guarded summary (`run-summary.json`: `dll_sha256`,
`harness_sha256`, `fixture_sha256`, `runtime_identity`, and the provider on the second stack) reports them all.

| | Value |
|---|---|
| Source | `e1ee6e88`, clean |
| Product DLL | `f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7` |
| `Info.json` (manifest) | `bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741` |
| Runtime harness | `94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a` |
| Fixture | `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7` |
| Loader at run time | the lab copy's Unity Mod Manager 0.33.2.0 (`f6f7e18a…`), Harmony 1.2.0.1 (`aa1cd483…`); compile-time pins are separate (`scripts/reference-pins.json`) |
| Game | `Kingmaker.exe` `94a779c5…`, `Assembly-CSharp.dll` `3b6450ff…` |
| Provider (second stack) | Call of the Wild 1.14.4c-2.1, assembly `4ebf8e1e…` |

The matching receipts are in [evidence/final/RECEIPTS.md](evidence/final/RECEIPTS.md), including this sequence's no-launch part run verbatim at `e1ee6e88` (clean checkout before and after the gate; every preflight above passed).

### Session 1 · movement (`r01-world-practice`, about 7 minutes after loading)

First visible frame: a box at the top centre reading **Flight lab / Gallery / Default controls / 180 s**. The flyer is grounded and
selected in the central carpeted hall of Irovetti's palace. After 180 s the run moves itself to the Jamandi throne room ("Aisle",
under the chandelier) with destination controls **on**, for 240 s.
Rehearsed on this exact source on both stacks (`final-k3e`: Flight alone `130610Z`, Call of the Wild `131426Z`): both setups ready, both timers run out, the end calm. The setup takes off and lands once before each timer, waiting for the takeoff to settle; if you press End at the very end of a takeoff, Flight says "wait for a safe height": press it again.

| Timer | Where | Try | Expected |
|---|---|---|---|
| Gallery 180–120 s | Irovetti's hall | Page Up once; a normal click on the carpet; hold Ctrl and move the mouse up and down; the mouse wheel | a rise to 0.5 m; level travel at that height; the green height guide follows the mouse and the wheel only zooms; one order per click |
| Gallery 120–0 s | the same | click elsewhere while flying; End | the course changes once; one landing; the flyer walks on a normal click |
| Aisle 240–120 s | the throne room | Page Up (from the ground it takes off to 0.5 m; it plans nothing); then point at the far end and click | the takeoff; then at the pointer the aerial ring and a thin green height line, neutral and with no price (in exploration the cursor asks for no route and moving costs nothing); the click checks the route and flies once |
| Aisle 120–0 s | the same | a new destination before arrival; End; a normal click | the course changes once, to the new point (nothing to price out of combat); one landing; the walk is the game's |

### Session 2 · combat (`s19-practice-open`, about 6 minutes after loading)

The site is Sprint 19's open ground at Nettles Crossing. First visible frame: **Flight lab / Turn-based fight / Default controls / 300 s**.
The flyer is grounded on its own first turn, with Acid Splash as its auto-use ability. Three melee kobolds, on their own AI, stand
about 8 to 9.5 m away, inside Acid Splash's approach radius (about 10.1 m).

Before handing over, the setup takes off once and lands, which proves the flyer carries its Wings. On this first turn that spends
1.0 m of the movement (12.19 m to 11.19 m), and the standard action stays.
Rehearsed on this exact source on both stacks (`final-k3e`: Flight alone `132306Z`, Call of the Wild `132948Z`): the setup ready with its 1.0 m charged, the timer run out, the end calm.

| Timer | Try | Expected |
|---|---|---|
| 300–240 s | click a kobold at once | in range already: Acid Splash is cast with no approach |
| next turn | Page Up first to take off (0.5 m of movement: Flight's approach rule is for a flyer in the air on its own turn; a walker is left to the game), then fly straight away from the kobolds with one ground click of about 4.5 m, so that about 1 m of the move action (6.1 m) is left; then click the nearest kobold | the kobolds may have moved, so read the distance first. Within Acid Splash's approach radius (about 10.1 m) it is cast with no approach. Beyond it, Flight compares the extra distance with what is left of the move action: more than is left, and Flight refuses it before moving, says why and keeps the standard action; less, and the approach is flown and the spell cast |
| a later turn | Page Up once per metre after the takeoff: 1.5, 2.5, 3.5, 4.5, then 5.5 m (each metre of climb costs 2 m of movement: three steps fit one turn's move action of 6.1 m, the other two the next turn's; a refusal names what is left), then end the turn | for the player to see what the kobolds do on their turns with the flyer high; Flight shows nothing for them. The lab's nearest comparison is not this session: `s19-height-open` (both stacks) puts the flyer at 5 m directly (not by these keys; 5.5 m was not run) beside a spear kobold, a kobold hunter with a shortbow and a grounded companion. With only the flyer up, both enemies attacked the grounded companion; with the whole party up, the spear kobold issued no command and the hunter shot the airborne companion. No enemy attack on the flyer was issued, so none was refused; leaving the spear kobold's reach drew its attack of opportunity at 0.5 m and none at 5 m |
| at 5.5 m | click a kobold within about 10 m | for the player to see: whether Acid Splash, a ranged spell, is cast from that height; the lab has not shown it. What the lab did show: in `s19-height-open` the flyer's own melee weapon (a flail, its auto-use cleared), clicked on the kobold below from 5 m, made no attack and no travel and kept the standard action: the game's own click issued no attack command (its cursor is the only feedback), so nothing reached Flight to refuse; the recorded Acid Splash casts in range are at 0.5 m (`s19-combat-open`) |
| last minute | write down the most obvious flaw, with the timer's time | – |

### Session 3 · a cold-restored Fly (optional; `s13-air-write`, then `s13-air-practice`, about 6 minutes after loading)

The writer runs on its own: a grounded companion casts Fly (Flight's own Fly on Flight alone, Call of the Wild's on its stack) on
the main character, who flies at 2.5 m, with a Wings companion at 1.5 m, in Jamandi's throne room, and it saves in the isolated
profile. The practice
is a fresh process that loads that save. Run the writer's preflight and launch as above with `-Scenario s13-air-write`; then the
practice's preflight and launch with `-Scenario s13-air-practice -WriterRunId <the writer's run ID>` (the `run=` value in the
writer's `native gate:` line). On any mismatch of the writer's archive, the gate refuses the practice before any launch.
Rehearsed on this exact source on both stacks (`final-k3e`: writer `133647Z` → practice `133752Z` on Flight alone, `134334Z` → `134457Z` with Call of
the Wild): restored airborne on the spell, the Fly command lit, the timer run out, the end calm.

| Timer | Try | Expected |
|---|---|---|
| 300–240 s | look before touching anything | the main character, Fly's recipient, 2.5 m up on Fly and the Wings companion at 1.5 m, as saved (the spell's caster stands on the ground); the Fly command lit: "Click to land from 2.5 m (the spell goes on) … Fly: 4:53 left" |
| 240–120 s | a normal click along the aisle | level travel at 2.5 m |
| 120–0 s | the Fly command (or End), then a normal click | one landing, the spell still on; the walk is the game's |
| left alone | – | Fly runs out about 7 s before the timer ends: the recipient drifts down at the spell's own rate, orders refused, and lands |

These sessions do not include:
- real controller delivery (the lab's controller cells are injected);
- the low doorway or a mixed selection;
- a scripted scene;
- Mass Fly or Overland Flight (Spell flight on).

Their lab records are in the coverage below. What the hands and eyes find is the owner's judgement. A passing receipt certifies the
setup, the timers and a calm end only.

## Coverage on this candidate

The frozen product is the round-3 product: DLL `f582c0f5…` on this host, its source unchanged since `e1ee6e88`. The round-4
commit `2436054c` changes the harness only (the sharp-turn price check). Every row below ran on that DLL: battery `final-r4` on
`2436054c`, 31 December 2026, 93 guarded runs on both stacks; block `final-r4b` on the same commit, the eight remaining journeys
(16 runs); and, from round 3 on the same product, `final-r3b` (the climb confirmation and the control lock) and `final-k3e` (the
practice source). Each run released its reservation and left no leak. **Pass** is the run's scripted verdict; otherwise the
failing cells are named, from the harness's checks and from the independent verifier's own verdict. Every failure repeats a
[retained failure](#retained-failures-and-open-cells) with the same cause; none is new (the S18 Take rejection by the verifier,
named for the first time here, failed in every FINAL run). **‡** follows a cell result beyond that cell's attempts (blocked in
its sprint or exhausted in FINAL): a diagnostic observation only, not qualification evidence, whether it passed or failed; the
run's other cells keep their own standing ([attempts beyond two](#attempts-beyond-two)). Run IDs are the time of day on 31 December (`HHMMSSZ`), from `final-r4` unless another block is named; the
[attempt ledger](evidence/final/LEDGER.md) has every attempt.

| Journey | What a player would recognize | Scenario | Flight alone | With Call of the Wild |
|---|---|---|---|---|
| Start and finish | take off, Ctrl aim (injected Ctrl samples), height changes by direct altitude commands, travel, land, walk away | `s15-direct-open` | pass `143405Z` | pass `143626Z`; beyond their attempts ‡: the touchdown (two failures before; see attempts) passed |
| | a height key: Page Up through the game window's key messages after a five-foot step, 0.5 → 1.5 m for 2 m of movement | `s19-next-open` | pass `152139Z` | pass `152628Z` |
| | the floor guard under a hover | `r01-floor-guard` | pass `143906Z` | pass `144120Z` |
| | real-time play | `s16-realtime-open` | pass `144356Z` | pass `144636Z` |
| | real-time play with Fly | `s16-realtime-spell-open` | pass `144937Z` | pass `145223Z` |
| | the throne-room crossing under the chandelier | `r01-throne-crossing` | cells: the refusal across the bay: at 0.9 s no label and no red refusal (cause unconfirmed) ‡ `181309Z` (`final-r4b`) | cells: the refusal across the bay: at 0.9 s no label and no red refusal (cause unconfirmed) ‡ `181403Z` (`final-r4b`) |
| Combat | turn-based approach, refusal and reasons | `s19-combat-open` | cells: obstructed target (no such geometry at the site) ‡ `145529Z`; beyond their attempts ‡: the walker's spent comparison passed | cells: obstructed target (no such geometry at the site) ‡ `150446Z` |
| | real-time approach and auto-use (casts) | `s19-combat-rt-open` | pass `151432Z` | pass `151753Z` |
| | the next legal move after an approach | `s19-next-open` | pass `152139Z` | pass `152628Z` |
| | threat with height in both directions | `s19-height-open` | pass `153153Z` | pass `153617Z` |
| | Fly-boundary approaches | `s19-combat-spell-open` | cells: boundary pursuit ‡, boundary stop ‡, obstructed target (no such geometry at the site) ‡ `181517Z` (`final-r4b`); beyond their attempts ‡: the flyer's spent cell passed | cells: boundary pursuit ‡, boundary stop ‡, obstructed target (no such geometry at the site) ‡ `182501Z` (`final-r4b`); beyond their attempts ‡: the flyer's spent cell, the walker's spent comparison passed |
| Rules (Maneuverability pilot on) | a sharp turn priced (debit against the shown price), rolled and logged once; a failed one spends nothing, is refused again with its alternatives; a straight order after it; available next turn | `s16-orders-open` | cells: a turn-based failure's lockout in real time ‡ `154105Z` | cells: a turn-based failure's lockout in real time ‡ `154322Z` |
| | the price shown against the price charged (below) | `s16-orders-open` | 90° sharp turn shown 3.524 m, charged 3.555 m; next turn 3.556 m | shown 3.524 m, charged 3.514 m; next turn 3.560 m |
| | a refused destination, then a valid order on the same input | `s16-orders-open` | the failed 154° turn clicked again twice: refused, nothing charged or moved (the balance 9.738 m kept); then a straight order: shown 2.000 m, charged 2.033 m, carried out | the same (9.741 m kept); charged 2.013 m |
| | a piloted Wings turn: measured prices, a redirect, a voluntary landing while moving, a paid touchdown | `s15-turn-wings-pilot-open` | pass `154601Z` | pass `154811Z` |
| | a wing hit | `s16-winghit-open` | pass `155041Z` | pass `155227Z` |
| | Fly checks on steep climbs with mouse and keys | `s18-climb-checks-open` | cells: controller (no controller input in the lab) ‡ `155434Z` | cells: controller (no controller input in the lab) ‡ `155711Z` |
| Input | gamepad mode traces | `s04-gamepad-open` | pass `160005Z` | pass `160246Z` |
| | gamepad destinations: short Land refused, moving Land, a miss, an edit and a Stop | `s09-pad-edges-open` | pass `160546Z`; beyond their attempts ‡: the moving Land (blocked in S17) passed | pass `160745Z`; beyond their attempts ‡: the moving Land (blocked in S17) passed |
| | gamepad: a refused Land while moving keeps the glide; a waiting order refused, then landed | `s09-pad-supersede-open` | pass `161003Z` | pass `161157Z` |
| | a direct order reversed on the owner's walk | `s18-walk-owner-open` | cells: both reversal samples, not shown by design ‡ `183517Z` (`final-r4b`) | cells: both reversal samples, not shown by design ‡ `183700Z` (`final-r4b`) |
| | party heights and formation slots | `s22-formation-open` | cells: on-side ‡, stop one ‡, replace one (destinations on) ‡ `161411Z`; beyond their attempts ‡: formation off, formation off-held, formation off-side, formation on, formation on-held, Take passed | cells: on-side ‡, stop one ‡, replace one (destinations on) ‡ `161805Z`; beyond their attempts ‡: formation off, formation off-held, formation off-side, formation on, Take passed |
| | S18 formation | `s18-formation-open` | cells: off ‡, off-held ‡, on ‡, on-held ‡, Take, rejected by the independent verifier (a member stationary between two samples; the harness's own Take check passes) ‡ `183857Z` (`final-r4b`) | cells: off ‡, off-held ‡, on ‡, on-held ‡, Take, rejected by the independent verifier (a member stationary between two samples; the harness's own Take check passes) ‡ `184237Z` (`final-r4b`) |
| Environment | the tavern doorway and Vordakai's arch; the direct reversal in time and late | `s20-passage` | cells: the arch setup lost the flyer's turn ‡ `162539Z` | cells: the arch setup lost the flyer's turn `163228Z` |
| | the low doorway on the flyer's turn: quoted price, Stop, redirect, an unaffordable course refused, a sill | `s16-passage-turn` | pass `163937Z` | pass `164229Z` |
| | leaving by the game's exit with flyers | `s16-gather-open` | the exit (carried) passes; the verdict fails on the world-map teardown observation ‡ `165544Z`; beyond their attempts ‡: the cancelled gather, the ordinary gather passed | the exit (carried) passes; the verdict fails on the world-map teardown observation ‡ `165739Z`; beyond their attempts ‡: the cancelled gather, the ordinary gather passed |
| | an indoor room and arch | `s16-indoor` | cells: the arch turn ‡ `184641Z` (`final-r4b`) | pass `184900Z` (`final-r4b`); beyond their attempts ‡: the arch turn passed |
| | the controller passage | `s17-pad-passage` | cells: the controller order beside the doorway ‡ `185136Z` (`final-r4b`) | cells: the controller order beside the doorway ‡ `185304Z` (`final-r4b`) |
| | a Grease area: grounded ally inside, the flyer above it outside, inside after landing | `s02-movement-open` | the hazard cells pass; only the four stale Sprint 2 movement-cost cells fail `164542Z` | the hazard cells pass; only the four stale Sprint 2 movement-cost cells fail `164711Z` |
| | Glitterdust and a high flyer | `s26-dust-open` | pass `164856Z` | pass `165210Z` |
| | falling damage (lab-only) | `s23-fall-open` | pass `185450Z` (`final-r4b`) | pass `185700Z` (`final-r4b`) |
| Continuity | Fly's descent when it ends | `s13-fly-descent-open` | pass `165953Z` | pass `170339Z` |
| | empty AI interruptions and climbs | `s21-interrupt-open` | cells: brain off ‡, brain off in real time ‡ `162210Z` | cells: brain off ‡, brain off in real time ‡ `162344Z` |
| | FINAL: a waiting climb confirmation survives an empty AI interruption, also with a held panel press; a Stop or a control lock ends it | `final-confirm-open` | pass `125149Z` (`final-r3b`) | pass `125437Z` (`final-r3b`) |
| | FINAL: the game's cutscene control lock ends a climb; the next climb is taken | `final-lock-open` | pass `125746Z` (`final-r3b`) | pass `125900Z` (`final-r3b`) |
| | a course's walk through a selection change, a pause, Wings turned off, combat starting and Flight disabled | `s17-lifecycle` | cells: the two knock-out cells (prerequisites not met; the knock-out is described below) ‡ `185933Z` (`final-r4b`) | cells: the two knock-out cells (prerequisites not met; the knock-out is described below) ‡ `190242Z` (`final-r4b`) |
| | Flight disabled in a fight | `s17-disable-open` | pass `170750Z`; beyond their attempts ‡: the real-time cancellation (blocked in S17; the identity cell credited) passed | pass `170948Z`; beyond their attempts ‡: the real-time cancellation (blocked in S17; the identity cell credited) passed |
| Saves | Flight refuses a save while climbing, travelling, descending and landing, accepts it at rest | `s17-save-motion-write` | pass `172313Z`; beyond their attempts ‡: the motion writer (blocked on Flight alone in S17) passed | pass `172403Z` |
| | a save on the grounded part of a passage walk, a fresh reader | `s20-save-walk-write` → `s20-save-walk-read` | pass `172514Z` → pass `172615Z` | pass `174121Z` → pass `174241Z` |
| | a hovering save after a fight (the game refuses during it), a fresh reader | `s17-save-fight-write` → `s17-save-fight-read` | pass `172700Z` → pass `172818Z` | pass `174347Z` → pass `174523Z` |
| | Mass Fly save (a harness request), a fresh reader | `s15-mass-pair-write` → `s15-mass-pair-read` | pass `172901Z` → pass `173025Z` | pass `174625Z` → pass `174810Z` |
| | an indoor hover save, slots reread | `s12-indoor-write` → `s12-slots` | pass `173630Z` → pass `173717Z` | pass `175641Z` → pass `175747Z` |
| | Flight removed and returned (Call of the Wild stays installed on its stack) | `s12-indoor-write` → `s12-absent-write` → `s12-return-read` | pass `173906Z` → pass `173954Z` → pass `174039Z` | pass `180005Z` → pass `180113Z` → pass `180219Z` |
| | Fly learned (each stack's own Fly), saved, cold-read | `s13-learn-write` → `s13-learn-read` | pass `173113Z` → pass `173205Z` | pass `174920Z` → pass `175034Z` |
| | Fly in the air saved, cold-read, the spell ends, the companion lands | `s13-air-write` → `s13-air-read` | pass `173254Z` → pass `173357Z` | pass `175141Z` → pass `175303Z` |
| | Flight removed and returned with Call of the Wild's Fly in the air | `s13-air-write` → `s13-air-absent-write` → `s13-air-return-read` | – (provider only) | pass `180322Z` → pass `180444Z` → pass `180550Z` |
| | an exit hover save, cold-read, landed | `s12-exit-write` → `s12-exit-read` | pass `173452Z` → pass `173544Z` | pass `175420Z` → pass `175533Z` |
| Spells (Spell flight on) | Mass Fly on ordinary members | `s24-mass-ordinary-open` | pass `171211Z` | pass `171346Z` |
| | Overland Flight | `s25-overland-open` | pass `171540Z` | pass `171704Z` |
| Practice | the combat practice's setup and calm end | `s19-practice-open` | pass `132306Z` (`final-k3e`) | pass `132948Z` (`final-k3e`) |
| | the world practice's setup, timers and calm end | `r01-world-practice` | pass `130610Z` (`final-k3e`) | pass `131426Z` (`final-k3e`) |
| | the cold-restored Fly practice: restored airborne on the stack's Fly, the Fly command lit, the timer and a calm end | `s13-air-write` → `s13-air-practice` | pass `133647Z` (`final-k3e`) → pass `133752Z` (`final-k3e`) | pass `134334Z` (`final-k3e`) → pass `134457Z` (`final-k3e`) |
| Performance | Flight's own cost: grounded, hovering, flying, disabled | `s17-cost-open` | pass `171849Z` | pass `172052Z` |

### History: the round-2 product

These rows ran on the round-2 product (DLL `8adb27a0…`). The round-3 change (R2-F3, in `FlightPanel` and `FlightAim`) makes
them history for each cell, not evidence for the frozen product; the retained failures below cite them. Battery `final-r2` on `3ed9ca9b` (the round-2 product,
DLL `8adb27a0…` on this host), 31 December 2026, 112 guarded runs with the
reservation released and no leak, then the follow-up blocks `final-r2b` to `final-r2e` (the same product DLL; harness corrections
only, each named in [evidence/final](evidence/final/README.md#round-2-harness-corrections-found-by-final-r2)) for the rows marked †. **Pass** is the run's scripted verdict; otherwise the failing cells are named, and the
[retained failures](#retained-failures-and-open-cells) say which earlier run each repeats. Run IDs are the time of day on
31 December (`HHMMSSZ`); the [attempt ledger](evidence/final/LEDGER.md) has every attempt.

| Journey | What a player would recognize | Scenario | Flight alone | With Call of the Wild |
|---|---|---|---|---|
| Start and finish | take off, height keys, Ctrl aim, travel, land, walk away | `s15-direct-open` | pass `042603Z` | pass `042824Z` |
| | the floor guard under a hover | `r01-floor-guard` | pass `045033Z` | pass `045248Z` |
| | real-time play, also with Fly | `s16-realtime-open`, `s16-realtime-spell-open` | pass `043104Z`, `043643Z` | pass `043343Z`, `043934Z` |
| | the throne-room crossing under the chandelier † | `r01-throne-crossing` | cell: the refusal under the chandelier drew no preview (climb now reached) `094018Z`; first attempt `081708Z` failed the climb's fixed wait | the same `094110Z`; first `081759Z` |
| Combat | turn-based approach, refusal and reasons | `s19-combat-open` | cell: obstructed target (no such geometry at the site) `045525Z` | the same `050452Z` |
| | real-time approach and auto-use | `s19-combat-rt-open` | pass `051442Z` | pass `051806Z` |
| | the next legal move after an approach (pilot off) | `s19-next-open` | pass `054149Z` | pass `054638Z` |
| | threat with height in both directions | `s19-height-open` | pass `055151Z` | pass `055558Z` |
| | Fly-boundary approaches | `s19-combat-spell-open` | cells: boundary pursuit and stop, obstructed `052148Z` | cells: boundary pursuit, obstructed, the spent pair `053122Z` |
| Rules (Maneuverability pilot on) | a sharp turn priced, rolled and logged once; a failed one spends nothing, is refused again with its alternatives, logged once; available next turn | `s16-orders-open` | every cell but one: a turn-based failure's lockout in real time `080115Z` | the same `080333Z` |
| | the price shown against the price charged (below) | `s16-orders-open` | 90° sharp turn shown 3.524 m, charged 3.514 m and 3.528 m | shown 3.524 m, charged 3.487 m and 3.540 m |
| | a refused destination, then a valid order on the same input | `s16-orders-open` | the failed 154° turn clicked again: refused, its reason shown, nothing charged or moved; then a straight order: shown 2.000 m, charged 1.975 m, carried out | the same; charged 2.023 m |
| | a piloted Wings turn: measured vertical prices, a redirect with one interrupted charge, a voluntary landing while moving keeps Wings, a paid touchdown | `s15-turn-wings-pilot-open` | pass `081228Z` | pass `081439Z` |
| | Fly checks on steep climbs with mouse and keys | `s18-climb-checks-open` | cell: controller (no controller input in the lab) `062731Z` | the same `063008Z` |
| | a wing hit | `s16-winghit-open` | pass `075407Z` | pass `075553Z` |
| Input | gamepad mode traces | `s04-gamepad-open` | pass `063729Z` | pass `064006Z` |
| | gamepad destinations: a short Land refused with height and budget kept; a moving Land while ascending and descending; a miss, an edit and a genuine Stop | `s09-pad-edges-open` | pass `081909Z` | pass `082106Z` |
| | gamepad: a refused Land while moving keeps the legal glide at its quote; a waiting order refused, then landed | `s09-pad-supersede-open` | pass `082324Z` | pass `082517Z` |
| | a direct order reversed on the owner's walk | `s18-walk-owner-open` | cells: both reversal samples listed as not shown by design `064300Z` | the same `064442Z` |
| | party heights and formation slots | `s22-formation-open` | cells: on-side, stop one and replace one (destinations on) `072357Z` | the same and Take `072743Z` |
| | S18 formation | `s18-formation-open` | cells: off, off-held, on, on-held, and Take rejected by the independent verifier (the harness's Take check passed) `073148Z` | the same, Take failing both the harness and the verifier `073533Z` |
| Environment | the tavern doorway and Vordakai's arch; the direct reversal in time and late | `s20-passage` | cells: the arch fight and the in-time setup lost the flyer's turn `065143Z` | pass `065813Z` |
| | the low doorway on the flyer's turn: quoted price charged, Stop, redirect, an unaffordable course refused with its price, a sill, Stop during a landing | `s16-passage-turn` | pass `080613Z` | pass `080911Z` |
| | leaving by the game's exit with flyers | `s16-gather-open` | every gameplay cell passes, the exit included; verdict failed by the world-map teardown observation `070510Z` | the same `070704Z` |
| | an indoor room and arch | `s16-indoor` | cell: the arch turn `064647Z` | the same `064905Z` |
| | the controller passage | `s17-pad-passage` | cell: the controller order beside the doorway `073940Z` | the same `074106Z` |
| | a Grease area on the ground: the grounded ally inside, the flyer above it outside, the flyer inside after landing | `s02-movement-open` (hazard cells) | pass `075758Z` | pass `075924Z` |
| | Glitterdust and a high flyer | `s26-dust-open` | pass `070918Z` | pass `071231Z` |
| | falling damage (lab-only) | `s23-fall-open` | pass `074253Z` | pass `074503Z` |
| Continuity | Fly's descent when it ends | `s13-fly-descent-open` | pass `044239Z` | pass `044625Z` |
| | empty AI interruptions and climbs | `s21-interrupt-open` | cells: the two brain-off cells `071605Z` | the same `071739Z` |
| | FINAL: a waiting climb confirmation survives an empty AI interruption; a Stop or a control lock ends it | `final-confirm-open` | pass `041835Z` | pass `042045Z` |
| | FINAL: the game's cutscene control lock ends a climb; the next climb is taken | `final-lock-open` | pass `042313Z` | pass `042427Z` |
| | a course's walk through a selection change, a pause, Wings turned off, combat starting and Flight disabled | `s17-lifecycle` | every cell but the two knock-out cells (prerequisites not met; the knock-out itself is described below) `083142Z` | the same `083450Z` |
| | Flight disabled in a fight | `s17-disable-open` | pass `071934Z` | pass `072135Z` |
| Saves | Flight refuses a save while climbing, travelling, descending and landing (the earlier slot kept), accepts it at rest | `s17-save-motion-write` | pass `082732Z` | pass `082822Z` |
| | a save on the grounded part of a passage walk, then a fresh reader † | `s20-save-walk-write` → `-read` | pass `105331Z` → pass `105432Z` (`final-r2d`); the writer's first runs failed on the companion rule, then the reader on its companion pick (corrected) | pass `105517Z` → pass `105639Z` (`final-r2d`), the same history |
| | a hovering save after a fight, fresh reader process (the game refuses the save during the fight) | `s17-save-fight-write` → `-read` | pass `083821Z` → pass `083940Z` | pass `084023Z` → pass `084202Z` |
| | Mass Fly save (a harness request, not ordinary admission), fresh reader | `s15-mass-pair-write` → `-read` | pass `084305Z` → pass `084429Z` | pass `084517Z` → pass `084702Z` |
| | an indoor hover save, slots reread | `s12-indoor-write` → `s12-slots` | pass `084810Z` → pass `084857Z` | pass `085047Z` → pass `085155Z` |
| | Flight removed and returned: a save with Flight absent (Call of the Wild stays installed on its stack), then a reader with Flight back † | `s12-indoor-write` → `s12-absent-write` → `s12-return-read` | pass `094459Z` → pass `094546Z` → pass `094631Z` | pass `094713Z` → pass `094821Z` → pass `094928Z` |
| | Fly learned, saved, cold-read: Flight's own Fly on Flight alone, Call of the Wild's Fly on its stack | `s13-learn-write` → `-read` | pass `085843Z` → pass `085937Z` | pass `090027Z` → pass `090142Z` |
| | Fly in the air (each stack's own Fly, as above) saved, cold-read, the spell ends, the companion lands † | `s13-air-write` → `-read` | pass `095029Z` → pass `095132Z` | pass `095226Z` → pass `095350Z` |
| | an exit hover save, cold-read, landed † | `s12-exit-write` → `-read` | pass `095507Z` → pass `095559Z` | pass `095646Z` → pass `095759Z` |
| | Flight removed and returned with Call of the Wild's Fly in the air; the provider stays installed throughout † | `s13-air-write` → `s13-air-absent-write` → `s13-air-return-read` | – (provider only) | pass `095904Z` → pass `100028Z` → pass `100135Z` |
| Spells (Spell flight on) | Mass Fly on ordinary members | `s24-mass-ordinary-open` | pass `074733Z` | pass `074906Z` |
| | Overland Flight | `s25-overland-open` | pass `075100Z` | pass `075223Z` |
| Practice | the combat practice's setup and calm end † | `s19-practice-open` | pass `132306Z` (`final-k3e`, the practice source); also `114638Z`, `060038Z`; the setup failed in `final-r2d` `111442Z` the same way as the world practice | pass `132948Z` (`final-k3e`); also `115322Z`, `060724Z`; failed `111624Z` the same way |
| | the world practice's setup, timers and calm end (the setup waits for the takeoff to settle) † | `r01-world-practice` | pass `130610Z` (`final-k3e`, the practice source); also `112943Z`, `101507Z`, `105745Z`; the setup failed in `061432Z` and `093119Z` (it landed during the takeoff's last leg) | pass `131426Z` (`final-k3e`); also `113759Z`, `061852Z`, `102324Z`, `110602Z`; failed `093537Z` the same way |
| | the cold-restored Fly practice: restored airborne on the stack's Fly, the Fly command lit, the timer and a calm end † | `s13-air-write` → `s13-air-practice` | pass `133647Z` → pass `133752Z` (`final-k3e`); also `121507Z` → `121610Z` | pass `134334Z` → pass `134457Z`; also `122152Z` → `122313Z` |
| Performance | Flight's own cost: grounded idle, hovering idle, flying, and idle with Flight disabled † | `s17-cost-open` | pass `092656Z` | pass `092858Z` |

**The sharp-turn price.** In `s16-orders-open` (destination controls and the pilot on, the flyer's own turn, injected pointer and floor point resolved by the game's ground click, Flight's die forced to 20 for a success and to 1 for the failure) the label shown before the click read "Cost 11.6 ft … (move 6.6 ft + 90° sharp 5 ft = 11.6 ft) · Fly check DC 15 (sharp turn 90°): Fly +2, 40% to succeed", that is 3.524 m (2.000 m of movement and the 5 ft fee, 1.524 m); the turn's movement then fell by the amounts in the table, within 0.04 m of the shown price, with one roll and one combat-log line. Since round 4 the run checks this itself ("orders bend price": the debit within 0.35 m of the shown price, the passage price rule, and the shown price at least the distance moved plus the 5 ft fee, less 0.35 m) and records the order's balance before and after. On the frozen product (`final-r4`) it passed on both stacks: Flight alone `154105Z`, the balance 13.292 → 9.738 m (3.555 m charged for 2.001 m moved), and next turn 16.268 → 12.711 m (3.556 m); Call of the Wild `154322Z`, 13.255 → 9.741 m (3.514 m) and 16.271 → 12.711 m (3.560 m). The failed turn and both retries left the balance unchanged (9.738 m, 9.741 m); the straight order after them, shown 2.000 m, charged 2.033 m and 2.013 m. The two rules are `PriceRules`, whose offline tests pass these measured turns and fail a missing fee (in the quote or the debit), a debit 0.36 m off the quote, twice the fee and a missing reading; rerun with them at `25db0712` (`final-r4c`, the same DLL) the check passed again on both stacks: Flight alone `192824Z` 13.295 → 9.753 m (3.542 m), next turn 3.539 m; Call of the Wild `193043Z` 13.294 → 9.718 m (3.576 m), next turn 3.537 m; the failed turn again charged nothing, and the real-time lockout failed again on both. The failed turn (shown 3.528 m, die 1) charged nothing and moved nothing; the same turn clicked again was refused without a roll and with its alternatives ("Fly on within 45° of your heading, change height in place or land"); the straight order that followed was carried out at its shown price. The gamepad's recovered preview (`s09-pad-edges-open`, "miss, edit, retain") ends in a cancel with no order, so it is not counted as a retry.

`s02-movement-open`'s four movement-cost cells date from Sprint 2, when a takeoff, climb or landing in combat was charged at once; a
takeoff is now pending until it settles, so they read nothing (product report 0, engine debit 0) and the climb after it is refused
"wait for a safe height". They are stale, not evidence either way; combat movement costs are shown by `s19-practice-open` (launch and
landing charge their 1 m ± 0.05), `s15-turn-wings-pilot-open` and `s16-passage-turn` above.

**How a cold restore is bound.** Each writer → reader row above is one guarded pair on one stack and one build: the reader's
recorded input hash equals the writer's settled archive hash and the transfer hash in its guarded summary (for example
`s13-learn` on Flight alone: `085843Z`'s archive `13c49fd9…` is `085937Z`'s input). The sanitized records in
[evidence/final/records](evidence/final/records) carry, per run, a `transfer` section: the writer, the transfer hash, the saved and
loaded snapshots (actor, source, height, support), the loaded state and the first actions after the load (the walk or takeoff).
The Mass Fly pair's cast is a harness request, not ordinary spell admission; the fight pair's refusal during combat is the game's,
not Flight's.

Never run on the candidate: real controller delivery, a scripted cutscene in a campaign (the lock cells drive the game's own
lock command), Feather Fall, the owner's own hands on any of it, and every row of the S27 research and the S28 lab pilot outside
their own drafts. Two continuity cases remain open, each with its impediment and the smallest next probe:
- **Overland Flight across a save and a load.** No writer/reader trial exists for it (`s25-overland-open` is single-process). The
  risk: a save at rest on Overland Flight could load grounded or without the spell's flight. The next probe: an `s25-overland`
  writer → reader pair modelled on `s15-mass-pair` (cast, hover at rest, save; a fresh reader checks the restored source and height
  or the grounded fallback, then a takeoff).
- **A flyer knocked out in the air: observed once per stack, not judged.** In `s17-lifecycle`'s "unconscious in combat" cell
  (`final-r2` `083142Z` Flight alone, `083450Z` Call of the Wild; on the frozen product `final-r4b` `185933Z` and `190242Z` ‡, the
  same record) the course was clicked but its walk never began (the step at the event, at the firing and at the decisive hit all
  empty), so the cell's verdict is not shown. What the record does show, the same on both stacks:
  - a Wings flyer that had taken off in real-time combat was brought below zero by the harness: scripted damage rules from its enemy
    (`RuleDealDamage` through the game's rulebook, up to three, in consecutive frames). The party was in combat at the decisive hit,
    the second, which left the flyer at −2 hit points, unconscious and alive (not dead). At the sample right after the hits (within
    1.5 s) the party was no longer in combat (`inCombat` false);
  - 4.5 s later (a 1.5 s settle, then a 3 s watch) Flight still held it in the air (`OwnedAltitude` set), with no command and no
    leg, and no message was shown; its height at the hit was not measured. No course was dropped or completed in this cell
    (`droppedDelta` and `completedDelta` 0). The stage "dropped: the course was stopped" and the walk result "Interrupt" about 7.4 m
    in its record are the previous, out-of-combat cell's (which did drop its course, `droppedDelta` 1), still reported by the
    product, not results of this hit;
  - the lab then cleared its damage; 6 s later it was still unconscious and unable to move (life state Unconscious): the game had
    not revived it in that time. Nothing here shows what happens later.
  - The risk: Flight has no rule for an unconscious flyer (only the wing-hit check is skipped for one), so an unconscious character
    can stay held in the air. What should happen (a landing, a fall) is a rule for the owner to decide.
  - The wing-hit cell's knock-out never ran: combat did not start after its enemy was placed (`inCombat` false). Out of combat a
    hit leaves a character at 1 hit point at least (both out-of-combat controls stayed at 1), so a knock-out needs combat.
  - The next probe: in real-time and in turn-based combat, a hovering flyer and a grounded companion beside it each brought below 0
    hit points by a scripted damage rule, recording for both, sampled over time: whether combat continues or ends, Flight's
    ownership, the flyer's height and any landing, the game's revival, and the first legal action each can take after reviving; a
    setup materially different from the exhausted cells.

## Retained failures and open cells

On the frozen product (`final-r4`, `final-r4b`) every failing cell repeats one listed here, with the same cause; its run IDs are
in the coverage table. Every failure on the round-2 product either repeats a failure recorded for the same cell before (in FINAL or in its sprint), is
in a cell first run in FINAL (marked new), or was a harness fault corrected in this round. Some of the repeated failures are
intermittent: they also passed in other runs (Take, the arch fight turn loss, the spend's margin), and each is named as such. Each first failure is kept and no tolerance was loosened (a harness correction gives a cell a new setup). Not every launch kept
the two-attempt rule: each FINAL battery re-ran whole scenarios on its new product, including cells whose two attempts were
already used; those launches are diagnostic observations, never qualification attempts, and the cells stay open
([attempts beyond two](#attempts-beyond-two)). Run IDs are the date-time prefix of each guarded run (`final-r2` first, then
the earlier FINAL block it repeats); every attempt is in the [attempt ledger](evidence/final/LEDGER.md).

- **Spent-movement pair, turn-based** (`s19-combat-open`). The cell needs the spend to leave less than 0.1 m of the move action
  (`CombatRules`, and the harness's spend of 5.04 m then 1.0 m by ground clicks). It is a setup margin, per stack and per actor, not
  missing geometry:
  - `final-k2`, Flight alone (`20261230T225815Z`): the **walker** comparison missed (the disabled walker was left 0.1078 m); the
    flyer's own spent cell passed at 0.0760 m, refused with its reason.
  - `final-k2`, Call of the Wild (`20261230T230739Z`): the **flyer** missed at 0.1039 m; the walker comparison passed at 0.0336 m.
  - `final-r2`: both cells pass on both stacks (Flight alone `045525Z`: walker 0.0877 m, flyer 0.0346 m; Call of the Wild
    `050452Z`: walker 0.0607 m, flyer 0.0452 m). Flight alone's walker pass is diagnostic: that comparison had already missed
    in S19 (`20261229T130833Z`, after the spend's last setup change) and in `final-k2`.
  - In the Fly-speed variant (`s19-combat-spell-open`, a 12.19 m move action) the spend can overshoot: a fifth spending click also
    took the standard action, leaving 0.0 m and no standard action, so the flyer's spent cell had nothing to refuse (`final-1`
    `190444Z` Flight alone; `final-r2` `053122Z` Call of the Wild, where the walker comparison also missed). In `final-r2` on Flight
    alone (`052148Z`) both spent cells pass; the flyer's pass is diagnostic (it had missed in S19 `20261229T114021Z` and in
    `final-1`).
- **Obstructed target, turn-based** (`s19-combat-open`, `s19-combat-spell-open`, both stacks, every run): the harness finds no point in
  range where the pointer sees the enemy and the actor has no line of sight ("no point within range …"). This one is missing geometry
  at the Nettles Crossing site, kept separate from the spent pair. Blocked in S19 on both stacks (twice: before and after the
  wider search `da20eefa`), so every FINAL run is diagnostic. Open, not passed.
- **Fly-boundary pursuit and stop** (`s19-combat-spell-open`, both stacks): the placement could not bring the remainder to the cell's
  0.3 m and 0.03 m margins (left 1.016 m and 0.997 m at placement in `052148Z`; on Call of the Wild in `053122Z` the stop cell
  passed and the pursuit left 0.988 m). Both cells were blocked in S19 after the 0.1 m ground step was restored (`c57499df`),
  except Call of the Wild's stop, which missed once in S19 (`20261229T152613Z`) and once in `final-1` (`191434Z`): its
  `053122Z` pass is diagnostic. Every FINAL result of these cells is diagnostic, except Call of the Wild's boundary stop in
  `final-1`, its second counted failure. Open, not passed.
- **Party formation, destinations on** (`s22-formation-open`, both stacks, deterministic in all seven runs: `final-1` `200019Z`,
  `200400Z`, `final-3` `213420Z`, `final-k2` `004020Z`, `004407Z`, and `072357Z`, `072743Z`). On-side, stop one and replace one
  were blocked in S22 (each failed twice in that sprint per stack: in its first two runs, except replace one on Flight alone,
  which failed in the first and the fourth), so every FINAL run of them is diagnostic. S22's other formation controls (off,
  off-held, on, on-held and off-side) also failed at least twice in S22 with no later change to their setup, so their FINAL passes
  are diagnostic too.
  The reproducible defect, the **missing Wings outbound**:
  - *Setup.* The scenario's diagnostic sequence on its outdoor spot: a Wings flyer at 1.37 m, a Fly recipient at 3.5 m and a walker,
    all three selected. Destinations **on**. The group starts from where the previous cell (`off-side`) left it, 4 m out and 5 m to
    the side.
  - *Step.* One ordinary ground click 9 m out (the outbound).
  - *Expected.* Each member is sent toward its own formation slot within 1.05 s of game time; the cell commits four orders.
  - *Actual.* The Wings flyer is not sent at all ("stationary: no dispatch of its own before the pause"; travel 0.00 m, no leg, three
    orders). The recorded passage decision for its line is "from 1.37 to 1.37 over 8.13 m: Fly 0.00–2.29 m … Land 2.29 m … lowest
    −1.32 at 2.72 m … land at 2.29 m (no floor to land on)": the low-passage planner (S20) plans a landing over a dip and, finding no
    floor there, the order is dropped. The Fly recipient's first move also goes to a provisional point (1.2, 12.0) before its slot.
    The `stop one` cell with destinations on fails after it in every run, and `replace one` in most (below).
  - *Passing neighbours, from different starts.* The cells run in sequence and each starts where the previous one ended, so no
    passing cell shares `on-side`'s start or route. `off-side` (destinations off) starts from `on-held`'s end, behind the start
    point: its Wings outbound route was 14.24 m with 3 points (`072357Z`; 14.27 m in `072743Z`), against `on-side`'s 8.12 m with 5
    points (8.13 m), and only `on-side`'s route recorded the landing over the dip. `on` and `on-held` (destinations on) also start
    behind the start point (outbound 14.26–14.30 m, 3 points) and pass in every run. Destinations on or off and the starting
    position are therefore not separated: which of them, or the dip on this particular route, withholds the order is not isolated.
  - *Next probe.* One bounded diagnostic run per stack of `on-side` and `off-side` alone, each from the same fixed starting slots
    (`off-side`'s end), so that only the destination setting differs, with the floor and clearance checks kept and the passage
    planner's decision and the reason a Wings order was withheld logged. If only destinations-on withholds it, the candidate fix to
    test is that a flyer keeps flying when the planned landing point has no floor. This is a new setup, not a third attempt of the
    exhausted cell.
  - S18's earlier formation cells (`s18-formation-open`: off, off-held, on, on-held) fail on both stacks in `final-1` and again in
    `final-r2` (`073148Z`, `073533Z`), and on the frozen product (`final-r4b` ‡); they were blocked in S18 (Flight alone
    `20261227T152852Z`, `155422Z`; Call of the Wild from `155720Z`), and the verifier's Take after its last correction
    (`576de1cf`; Flight alone `025559Z`, `041707Z`; Call of the Wild `033017Z`, `042100Z`, 28 December), so every FINAL run of
    them is diagnostic. Its Take is rejected by the independent verifier
    in every FINAL run, also where the harness's own Take check passes: "stationary member" (a member moved less than 0.2 m
    between two trail samples) on Flight alone in `final-1` `195229Z`, `final-r2` `073148Z` and `final-r4b` `183857Z`, and on
    Call of the Wild in `final-r2` `073533Z` (where the harness check failed too) and `final-r4b` `184237Z`; "wrong change of
    course, Stop or landing" on Call of the Wild in `final-1` `195612Z`. This is apart from S22's Take (the harness check, an
    intermittent, below).
  - `replace one` with destinations on fails in six of the seven runs (it passed once, Flight alone, `final-k2` `004020Z`, a
    diagnostic result: the cell was blocked in S22).
  - Take (S22's harness check: moving selection through an individual Stop and landing) failed once per stack in S22 (Flight alone
    `20261229T224915Z`, Call of the Wild `223924Z`) and once more in FINAL (Flight alone `final-1` `200019Z`; Call of the Wild
    `final-r2` `072743Z`, where S18's harness Take failed too, `073533Z`). It is exhausted on both stacks, so its later passes
    (Flight alone `final-3`, `final-k2`, `final-r2`, `final-r4`; Call of the Wild `final-r4`) are diagnostic. Each first failure
    is kept.
- **Direct reversal on the owner's walk** (`s18-walk-owner-open`, both stacks): the scenario no longer re-runs the descent-reversal
  samples (`WalkOwnerScenario`: "not run again; both samples listed as not shown"); the rule is covered by `NativeWalkOwnershipTests`.
  The newer passage scenario does show both reversals: "direct reversal: descent inTime" and "descent late" pass in `s20-passage` on
  both stacks in `final-k2` (`20261231T000717Z`, `001352Z`) and on Call of the Wild in `final-r2` (`065813Z`), within that
  scenario's scope (an airborne flyer reversed on the tavern doorway walk).
- **Leaving an area with flyers** (`s16-gather-open`, both stacks): every gameplay cell, including the exit through the game's own
  transition, passes, but the verdict fails because the harness's teardown observation throws on the world map (S20's record). The
  exit (`gather carried`) is credited here, not to `s20-passage`: its measurement was changed in S20 (`1b9d401c`, each member's
  distance and walk state read every frame), and it has not failed twice since. The ordinary and the cancelled gathers failed twice
  in S20 after their setup's last change (`7ebc9c22`), so their FINAL passes are diagnostic.
- **Controller climb check** (`s18-climb-checks-open`, both stacks): the lab cannot deliver controller input, so the controller cell
  never ran. Mouse and keys pass.
- **Controller passage** (`s17-pad-passage`, both stacks, `final-1` and `final-r2` `073940Z`, `074106Z`): identical to S17 Review
  14's runs; blocked since S17.
- **Arch turn indoors** (`s16-indoor`, both stacks): the arch turn is not shown. On the frozen product it failed again on Flight
  alone (`final-r4b` `184641Z`) and passed once with Call of the Wild (`184900Z`), its first pass in every recorded S17 and FINAL
  run. Both runs are beyond the cell's attempts (‡), so the pass is a diagnostic observation, not qualification evidence; the
  cell stays open.
- **Brain-off interruptions** (`s21-interrupt-open`, both stacks): the two cells with the flyer's AI off are not shown; the brain-on
  cells pass, and the two FINAL corrections have their own cells (`final-confirm-open`, `final-lock-open`).
- **Missing touchdown** (`s15-direct-open` with Call of the Wild): the independent verifier found no touchdown in S16
  (`20261224T080739Z`, the Sprint 15 evidence check of the clip), S17 (`20261225T005105Z`, the lab verdict) and `final-1`
  (`193632Z`, the Sprint 15 evidence check). Whether the two wordings are one check is uncertain; counted either way (as one, S16
  and S17; by wording, S16 and `final-1`), Call of the Wild's later passes (`final-k2`, `final-r2`, `final-r4`) are diagnostic.
  Flight alone failed once (S17 `20261225T160752Z`); its passes count.
- **Arch fight turn loss** (S20, Vordakai's arch): the first one or two turn-based fights after loading at the arch lose the flyer's
  turn; the cause is open. In `final-r2` on Flight alone (`065143Z`) the arch walk's setup and the in-time reversal's setup
  each lost the turn (`turnTakenBy` none, round 1 with no current unit), as in S20's `s20-6`; the reversal itself was not reached
  there, and it passed on Call of the Wild (`065813Z`) and on both stacks in `final-k2`. On the frozen product the arch setup
  failed on both stacks (`final-r4` `162539Z` ‡, `163228Z`): Flight alone's is exhausted since S20, so its FINAL results are
  diagnostic; Call of the Wild's is now exhausted too (S20 `s20-8` and `163228Z`); see [attempts beyond two](#attempts-beyond-two).
- **The refusal under the throne-room chandelier** (`r01-throne-crossing`, both stacks, new in FINAL: the scenario last ran in S12).
  Its first runs (`final-r2` `081708Z`, `081759Z`) failed the climb to 5.5 m on a fixed 2 s wait; with the climb awaited
  (`final-r2b` `094018Z`, `094110Z`) the flyer reaches 5.50 m, and then the order across the bay at that height, which S12 refused
  with a red preview naming the chandelier, showed at its one sample, 0.9 s after the pointer moved, no label, no permission and no
  red refusal (`line` empty, `allowed` and `red` false; the failing check's data is now in the records). Nothing moved, nothing
  was charged and no order was given. Both attempts are used; the frozen runs (`final-r4b` `181309Z`, `181403Z` ‡) repeat the same
  values and are diagnostic only. The cause is unconfirmed: whether the preview is late, absent or replaced is open.
  The next probe is the same cell with the aim's state logged over 3 s.
- **The world practice's setup** (`r01-world-practice`): it landed while the takeoff's last leg was still running, and Flight
  refused "wait for a safe height" (Flight alone `061432Z`, `093119Z`; Call of the Wild `093537Z`). The setup now waits for the
  takeoff to settle and passes on both stacks (`final-r2c`, `final-r2d`, `final-r2e`). The combat practice's setup failed the same
  way once on each stack (`final-r2d` `111442Z`, `111624Z`), gets the same wait and passes (`final-r2e`). A player pressing End at
  the very end of a takeoff sees the same refusal and presses again.
- **The movement-cost cells of `s02-movement-open`** (both stacks): Sprint 2's synchronous charges; stale, see the coverage note.
  Its hazard cells pass.

The parked drafts' own open findings (S19–S28, each with an owner decision recorded on its draft) are not repeated here; their review
pages list them.

### Attempts beyond two

A cell has two controlled attempts per stack; a run that misses the cell's own prerequisite (not shown) counts as a failed attempt,
and so does a rejection by the independent verifier. After two failures the cell is exhausted: a later run of the same setup is a
diagnostic observation, passes included, never qualification evidence. Only a recorded change to that cell's own setup (or a product
change made for that cell) restarts its count. The count runs across the cell's sprint and FINAL. The table below is generated from
every sanitized record from S19 on (`docs/evidence/sNN/records` and FINAL's): for each cell result on the frozen product, it lists
the result and the first two failures counted against it. The sprint pages before S19 have no per-run records; their blocks follow.
None of these setups is to be launched again; each cell's next probe is a materially different setup, named above where one is
known. Run IDs are times of day; sprint runs fall between 25 and 30 December, FINAL's on 30 and 31 December.

**Beyond their attempts on the frozen product, from the records** (all diagnostic):

| Scenario | Stack | Run | Cell | Result | Counted failures |
|---|---|---|---|---|---|
| `s19-combat-open` | Flight alone | `145529Z` | combat flyer obstructed | not shown | S19 `123008Z` (not shown), S19 `130833Z` (not shown) |
| `s19-combat-open` | Flight alone | `145529Z` | combat walker on spent | passed | S19 `130833Z` (not shown), `225815Z` (not shown) |
| `s19-combat-open` | Call of the Wild | `150446Z` | combat flyer obstructed | not shown | S19 `134111Z` (not shown), S19 `151636Z` (not shown) |
| `s18-climb-checks-open` | Flight alone | `155434Z` | climb checks controller | not shown | `192449Z` (not shown), `234333Z` (not shown) |
| `s18-climb-checks-open` | Call of the Wild | `155711Z` | climb checks controller | not shown | `192726Z` (not shown), `234608Z` (not shown) |
| `s22-formation-open` | Flight alone | `161411Z` | formation off | passed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation off-held | passed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation off-side | passed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation on | passed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation on-held | passed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation on-side | failed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation replace one | failed | S22 `220609Z`, S22 `232545Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation stop one | failed | S22 `220609Z`, S22 `223540Z` |
| `s22-formation-open` | Flight alone | `161411Z` | formation take | passed | S22 `224915Z`, `200019Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation off | passed | S22 `221234Z`, S22 `225313Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation off-held | passed | S22 `221234Z`, S22 `223924Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation off-side | passed | S22 `221234Z`, S22 `223924Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation on | passed | S22 `221234Z`, S22 `225313Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation on-side | failed | S22 `221234Z`, S22 `223924Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation replace one | failed | S22 `221234Z`, S22 `223924Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation stop one | failed | S22 `221234Z`, S22 `223924Z` |
| `s22-formation-open` | Call of the Wild | `161805Z` | formation take | passed | S22 `223924Z`, `072743Z` |
| `s21-interrupt-open` | Flight alone | `162210Z` | interrupt inactive brain | not shown | S21 `211220Z` (not shown), S21 `214940Z` (not shown) |
| `s21-interrupt-open` | Flight alone | `162210Z` | interrupt realtime brain | not shown | S21 `214940Z` (not shown), S21 `222204Z` (not shown) |
| `s21-interrupt-open` | Call of the Wild | `162344Z` | interrupt inactive brain | not shown | S21 `211542Z` (not shown), S21 `215115Z` (not shown) |
| `s21-interrupt-open` | Call of the Wild | `162344Z` | interrupt realtime brain | not shown | S21 `215115Z` (not shown), S21 `222541Z` (not shown) |
| `s20-passage` | Flight alone | `162539Z` | passage arch setup | failed | S20 `182646Z`, S20 `192756Z` |
| `s16-gather-open` | Flight alone | `165544Z` | gather cancelled | passed | S20 `164927Z` (not shown), S20 `172914Z` (not shown) |
| `s16-gather-open` | Flight alone | `165544Z` | gather ordinary | passed | S20 `163456Z`, S20 `193457Z` (not shown) |
| `s16-gather-open` | Flight alone | `165544Z` | verifier: teardown did not leave the unit grounded and released | failed | S20 `161622Z`, S20 `163456Z` |
| `s16-gather-open` | Call of the Wild | `165739Z` | gather cancelled | passed | S20 `165528Z` (not shown), S20 `173749Z` (not shown) |
| `s16-gather-open` | Call of the Wild | `165739Z` | gather ordinary | passed | S20 `165528Z`, S20 `175632Z` (not shown) |
| `s16-gather-open` | Call of the Wild | `165739Z` | verifier: teardown did not leave the unit grounded and released | failed | S20 `165528Z`, S20 `173749Z` |
| `s19-combat-spell-open` | Flight alone | `181517Z` | combat flyer boundary pursuit | not shown | S19 `131719Z` (not shown), S19 `145044Z` (not shown) |
| `s19-combat-spell-open` | Flight alone | `181517Z` | combat flyer boundary stop | not shown | S19 `131719Z` (not shown), S19 `145044Z` (not shown) |
| `s19-combat-spell-open` | Flight alone | `181517Z` | combat flyer obstructed | not shown | S19 `131719Z` (not shown), S19 `145044Z` (not shown) |
| `s19-combat-spell-open` | Flight alone | `181517Z` | combat flyer spent | passed | S19 `114021Z` (not shown), `190444Z` (not shown) |
| `s19-combat-spell-open` | Call of the Wild | `182501Z` | combat flyer boundary pursuit | not shown | S19 `135020Z` (not shown), S19 `152613Z` (not shown) |
| `s19-combat-spell-open` | Call of the Wild | `182501Z` | combat flyer boundary stop | not shown | S19 `152613Z` (not shown), `191434Z` (not shown) |
| `s19-combat-spell-open` | Call of the Wild | `182501Z` | combat flyer obstructed | not shown | S19 `135020Z` (not shown), S19 `152613Z` (not shown) |
| `s19-combat-spell-open` | Call of the Wild | `182501Z` | combat flyer spent | passed | S19 `152613Z` (not shown), `053122Z` (not shown) |
| `s19-combat-spell-open` | Call of the Wild | `182501Z` | combat walker on spent | passed | S19 `135020Z` (not shown), `191434Z` (not shown) |
| `s18-walk-owner-open` | Flight alone | `183517Z` | direct reversal: descent inTime | not shown | `181611Z` (not shown), `235832Z` (not shown) |
| `s18-walk-owner-open` | Flight alone | `183517Z` | direct reversal: descent late | not shown | `181611Z` (not shown), `235832Z` (not shown) |
| `s18-walk-owner-open` | Call of the Wild | `183700Z` | direct reversal: descent inTime | not shown | `181748Z` (not shown), `000013Z` (not shown) |
| `s18-walk-owner-open` | Call of the Wild | `183700Z` | direct reversal: descent late | not shown | `181748Z` (not shown), `000013Z` (not shown) |
| `s18-formation-open` | Flight alone | `183857Z` | formation off | failed | S22 `213402Z`, S22 `233350Z` |
| `s18-formation-open` | Flight alone | `183857Z` | formation off-held | failed | S22 `213402Z`, S22 `233350Z` |
| `s18-formation-open` | Flight alone | `183857Z` | formation on | failed | S22 `213402Z`, S22 `233350Z` |
| `s18-formation-open` | Flight alone | `183857Z` | formation on-held | failed | S22 `213402Z`, S22 `233350Z` |
| `s18-formation-open` | Flight alone | `183857Z` | verifier: Formation take | failed | S22 `233350Z`, `195229Z` |
| `s18-formation-open` | Call of the Wild | `184237Z` | formation off | failed | S22 `214011Z`, `195612Z` |
| `s18-formation-open` | Call of the Wild | `184237Z` | formation off-held | failed | S22 `214011Z`, `195612Z` |
| `s18-formation-open` | Call of the Wild | `184237Z` | formation on | failed | S22 `214011Z`, `195612Z` |
| `s18-formation-open` | Call of the Wild | `184237Z` | formation on-held | failed | S22 `214011Z`, `195612Z` |
| `s18-formation-open` | Call of the Wild | `184237Z` | verifier: Formation take | failed | S22 `214011Z`, `195612Z` |
| `s16-indoor` | Flight alone | `184641Z` | indoor arch turn | not shown | `194404Z` (not shown), `000213Z` (not shown) |
| `s16-indoor` | Call of the Wild | `184900Z` | indoor arch turn | passed | `194629Z` (not shown), `000431Z` (not shown) |
| `s17-pad-passage` | Flight alone | `185136Z` | pad passage | failed | `194914Z`, `073940Z` |
| `s17-pad-passage` | Call of the Wild | `185304Z` | pad passage | failed | `195041Z`, `074106Z` |
| `s16-orders-open` | Flight alone | `192824Z` | orders lockout | failed | `080115Z`, `154105Z` |
| `s16-orders-open` | Call of the Wild | `193043Z` | orders lockout | failed | `080333Z`, `154322Z` |

**Blocked on the sprint pages before S19** (no per-run records; every FINAL result of the cell is diagnostic):

| Cell (stack) | Blocked in | Counted failures | Frozen-product results |
|---|---|---|---|
| `s16-orders-open` the real-time lockout, its "taken" half (both) | S17; the later verdict change (`1a7cf7a8`) left it blocked | `s17-h8`, `s17-h9` (FREEZE-2 also names `s17-r2a` `052706Z`, `063008Z`) | failed `154105Z`, `154322Z`, `192824Z`, `193043Z`; the same runs' price, retry and next-turn cells are not affected |
| `s17-save-motion-write` (Flight alone) | S17 | `041049Z`, `043534Z` (the third, `051302Z`, not credited) | passed `172313Z`. Call of the Wild's writer is credited (S17 `052101Z`; `172403Z`) |
| `s16-indoor` the arch turn (both) | S17 (`s17-h8`, `s17-h9`; again at `s17-r12e`) | as named | failed `184641Z`, passed `184900Z` (Call of the Wild) |
| `s17-pad-passage` the controller order (both) | S17 | `s17-r14a` `084745Z`, `084919Z`; `s17-r14b` `090929Z`, `091103Z` | failed `185136Z`, `185304Z` |
| `s17-lifecycle` the knock-out in combat and the fallen wing hit (both) | S17 | `s17-r2a` `050429Z`, `060545Z`; `s17-r2b` `074839Z`, `082935Z` (the wing hit: `s17-h8`, `s17-h9`) | not shown `185933Z`, `190242Z` |
| `s09-pad-edges-open` the moving Land (both) | S17; corrections followed (`e55ce486`, `1b24df0b`) but FREEZE-2 keeps it blocked after them | `s17-s3s4a`, `s17-s4b` `065018Z`, `065223Z` | passed `160546Z`, `160745Z` |
| `s17-disable-open` the real-time cancellation (both) | S17; later verdict and recording work (`758101e8`, S21's identity check) is not a recorded fresh allowance | `s17-r14a` `084311Z`, `084517Z`; `s17-r14b` `090451Z`, `090700Z` | passed `170750Z`, `170948Z`; S21's identity cell is a new cell and is credited |
| `s18-climb-checks-open` the controller (both) | S18 | `s18-r2a` `213523Z`, `213800Z`; `s18-r2b` `230755Z`, `231042Z` | not shown `155434Z`, `155711Z` |
| `s18-walk-owner-open` the two descent reversals (both) | S18 (`s18-p1a`, `s18-p1b`); the scenario no longer runs them (`6caa3ca1`) | as named | not shown `183517Z`, `183700Z` |
| `s18-formation-open` off, off-held, on, on-held, and the verifier's Take (both) | S18 (the Take after `576de1cf`) | Flight alone `152852Z`, `155422Z`; Call of the Wild from `155720Z`; Take: Flight alone `025559Z`, `041707Z`, Call of the Wild `033017Z`, `042100Z` | failed `183857Z`, `184237Z` (also in the records table, counted there from S22) |
| `s15-direct-open` the touchdown (Call of the Wild) | S16 and S17, or S16 and `final-1` by the verifier's wording (uncertain whether the two wordings are one check) | S16 `20261224T080739Z`, S17 `20261225T005105Z`, `final-1` `193632Z` | passed `143626Z` |
| `r01-throne-crossing` the refusal across the bay (both) | FINAL: its climb's fixed wait (`final-r2`, the prerequisite missed) and the refusal (`final-r2b`); the climb's correction (`abe095b9`) is not taken as a fresh allowance for the refusal | `081708Z`, `094018Z` (Flight alone); `081759Z`, `094110Z` (Call of the Wild) | failed `181309Z`, `181403Z`; the 3 s logged probe was not run. Before FINAL the cell passed in every S11 and S12 run |

Counted, not beyond: the four movement-cost cells of `s02-movement-open` (they passed in every run after their setup's last
change, `81a1822c`, in S6; `final-r2` and `final-r4` are their two failures), and Call of the Wild's arch setup in `s20-passage`
(S20 `183449Z`, after `75803cc0`, and `final-r4` `163228Z`: its two counted failures; the cell is now exhausted, and its
`final-k2` and `final-r2` passes, between them, stand).

**Changes that restart a cell's count** (the records table counts only runs that include them):

| Cell | Change |
|---|---|
| the obstructed target (`s19-combat-open`, `s19-combat-spell-open`) | `da20eefa`: the wider obstructed-target search |
| the Fly-boundary pursuit and stop | `c57499df`: the 0.1 m ground step restored (the later stop-window change `0e951f1d` is a verdict change, not a setup change) |
| the spent cells | `dbaaf010`: the spend to about 1 m with coarse orders |
| `s21-interrupt-open` the inactive brain | `937434f7`: fresh evidence per character |
| `s20-passage` the arch setup and walk, the passage walk, the descent reversals | `75803cc0`: the arch settles 90 s after loading |
| `s16-gather-open` the ordinary and cancelled gathers | `7ebc9c22`: the exit through its overtip |
| `s16-gather-open` the exit (`gather carried`) | `1b9d401c`: each member's distance and walk state read every frame |
| `final-confirm-open` the empty interruptions | `94dda590`: the product's correction (R1-F3) |
| `r01-world-practice`, `s19-practice-open` the setups; `s20-save-walk-write` the companion | `cde54100`, `d132b716`: the setups wait for the takeoff to settle; the companion outside the party recorded, not judged |
| `s16-passage-turn` the turn-based setup and sill | `80a3eb79`: the surprise window waited out (S17) |
| `s09-pad-supersede-open` the pad's moving refusal | `e55ce486` (S17) |
| `s18-formation-open` stop one (destinations on) | `s18-r3a`'s materially different setup (`9ccfc2ac`, `5d9b5216`) |

## Not supported

- **No unit outside the controllable party.** Enemies, summons and charmed units are never flown; S28's lab pilot is harness-only.
- **Rules not implemented:** falling damage (lab-only), Feather Fall, cover from height, and reach weapons and touch spells at height.
- **No valued campaign:** neither the candidate nor the experimental learned spells.
- **No Overland Flight across a save and load:** it is not qualified.
