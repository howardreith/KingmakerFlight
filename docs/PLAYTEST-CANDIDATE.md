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
| Aisle 240–120 s | the throne room | Page Up; point at the far end and click | a height preview at the flyer, then at the pointer the aerial ring and a thin green height line, neutral and with no price (in exploration the cursor asks for no route and moving costs nothing); the click checks the route and flies once |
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
| a later turn | Page Up step by step toward 5 m, the height `s19-height-open` checks on both stacks (each 1 m step costs 2 m of movement, so from 0.5 m it takes two turns if you keep the standard action; a refusal names what is left), then end the turn | on the kobolds' turns their melee cannot reach a flyer 5 m up; they choose other actions. Flight shows no message for the AI's refused attacks (those are recorded for the lab only) |
| at 5 m | click a kobold within about 10 m | Acid Splash, a ranged spell, still connects |
| last minute | write down the most obvious flaw, with the timer's time | – |

### Session 3 · a cold-restored Fly (optional; `s13-air-write`, then `s13-air-practice`, about 6 minutes after loading)

The writer runs on its own: it puts the main character in the air on Fly (Flight's own Fly on Flight alone, Call of the Wild's
on its stack) at 2.5 m, with a Wings companion at 1.5 m, in Jamandi's throne room, and saves in the isolated profile. The practice
is a fresh process that loads that save. Run the writer's preflight and launch as above with `-Scenario s13-air-write`; then the
practice's preflight and launch with `-Scenario s13-air-practice -WriterRunId <the writer's run ID>` (the `run=` value in the
writer's `native gate:` line). On any mismatch of the writer's archive, the gate refuses the practice before any launch.
Rehearsed on this exact source on both stacks (`final-k3e`: writer `133647Z` → practice `133752Z` on Flight alone, `134334Z` → `134457Z` with Call of
the Wild): restored airborne on the spell, the Fly command lit, the timer run out, the end calm.

| Timer | Try | Expected |
|---|---|---|
| 300–240 s | look before touching anything | the caster 2.5 m up on Fly and the companion at 1.5 m, as saved; the Fly command lit: "Click to land from 2.5 m (the spell goes on) … Fly: 4:53 left" |
| 240–120 s | a normal click along the aisle | level travel at 2.5 m |
| 120–0 s | the Fly command (or End), then a normal click | one landing, the spell still on; the walk is the game's |
| left alone | – | Fly runs out about 7 s before the timer ends: the caster drifts down at the spell's own rate, orders refused, and lands |

These sessions do not include:
- real controller delivery (the lab's controller cells are injected);
- the low doorway or a mixed selection;
- a scripted scene;
- Mass Fly or Overland Flight (Spell flight on).

Their lab records are in the coverage below. What the hands and eyes find is the owner's judgement. A passing receipt certifies the
setup, the timers and a calm end only.

## Coverage on this candidate

The round-3 product (DLL `f582c0f5…`) adds only R2-F3 (a held panel press) to the round-2 product: it ran in `final-r3b` and the
practice rehearsals `final-k3e`. Every other row is on the round-2 product. Battery `final-r2` on `3ed9ca9b` (the round-2 product,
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
| | S18 formation | `s18-formation-open` | cells: off, off-held, on, on-held `073148Z` | the same and Take `073533Z` |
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
| | a course's walk through a selection change, a pause, Wings turned off, combat starting and Flight disabled | `s17-lifecycle` | every cell but the two knock-out cells (unshown) `083142Z` | the same `083450Z` |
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

**The sharp-turn price.** In `s16-orders-open` (destination controls and the pilot on, the flyer's own turn, injected pointer and floor point resolved by the game's ground click, Flight's die forced to 20 for a success and to 1 for the failure) the label shown before the click read "Cost 11.6 ft … (move 6.6 ft + 90° sharp 5 ft = 11.6 ft) · Fly check DC 15 (sharp turn 90°): Fly +2, 40% to succeed", that is 3.524 m; the turn's movement then fell by the amounts in the table, within 0.04 m of the shown price, with one roll and one combat-log line. The failed turn (shown 3.528 m, die 1) charged nothing and moved nothing; the same turn clicked again was refused without a roll and with its alternatives ("Fly on within 45° of your heading, change height in place or land"); the straight order that followed was carried out at its shown price. The gamepad's recovered preview (`s09-pad-edges-open`, "miss, edit, retain") ends in a cancel with no order, so it is not counted as a retry.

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
their own drafts. Two continuity cases are unobserved, each with its impediment and the smallest next probe:
- **Overland Flight across a save and a load.** No writer/reader trial exists for it (`s25-overland-open` is single-process). The
  risk: a save at rest on Overland Flight could load grounded or without the spell's flight. The next probe: an `s25-overland`
  writer → reader pair modelled on `s15-mass-pair` (cast, hover at rest, save; a fresh reader checks the restored source and height
  or the grounded fallback, then a takeoff).
- **A flyer knocked out or killed in the air.** `s17-lifecycle`'s two knock-out cells never reach their precondition (four runs in
  S17 and both in `final-r2`): in the wing-hit cell combat does not start after the enemy is placed (`inCombat` false), and in the
  course cell the decisive hit lands with no step of the course's walk under way. The risk: an unconscious flyer might stay held,
  skip its landing or be charged a check. The next probe: a hovering flyer out of combat, a single scripted damage event through
  the game's rule (forced dice) taking it below 0 hit points, observing the release, the landing, the grounded body and the next
  save's acceptance; a materially different setup from the exhausted cells.

## Retained failures and open cells

Every failure on the round-2 product either repeats a failure recorded for the same cell before (in FINAL or in its sprint), is
in a cell first run in FINAL (marked new), or was a harness fault corrected in this round. Some of the repeated failures are
intermittent: they also passed in other runs (Take, the arch fight turn loss, the spend's margin), and each is named as such. Each first failure is kept, no tolerance was loosened and no run was repeated to turn a cell
green (a harness correction gives a cell a new setup, never a third attempt of the old one). Run IDs are the date-time prefix of each guarded run (`final-r2` first, then
the earlier FINAL block it repeats); every attempt is in the [attempt ledger](evidence/final/LEDGER.md).

- **Spent-movement pair, turn-based** (`s19-combat-open`). The cell needs the spend to leave less than 0.1 m of the move action
  (`CombatRules`, and the harness's spend of 5.04 m then 1.0 m by ground clicks). It is a setup margin, per stack and per actor, not
  missing geometry:
  - `final-k2`, Flight alone (`20261230T225815Z`): the **walker** comparison missed (the disabled walker was left 0.1078 m); the
    flyer's own spent cell passed at 0.0760 m, refused with its reason.
  - `final-k2`, Call of the Wild (`20261230T230739Z`): the **flyer** missed at 0.1039 m; the walker comparison passed at 0.0336 m.
  - `final-r2`: both cells pass on both stacks (Flight alone `045525Z`: walker 0.0877 m, flyer 0.0346 m; Call of the Wild
    `050452Z`: walker 0.0607 m, flyer 0.0452 m).
  - In the Fly-speed variant (`s19-combat-spell-open`, a 12.19 m move action) the spend can overshoot: a fifth spending click also
    took the standard action, leaving 0.0 m and no standard action, so the flyer's spent cell had nothing to refuse (`final-1`
    `190444Z` Flight alone; `final-r2` `053122Z` Call of the Wild, where the walker comparison also missed). In `final-r2` on Flight
    alone (`052148Z`) both spent cells pass.
- **Obstructed target, turn-based** (`s19-combat-open`, `s19-combat-spell-open`, both stacks, every run): the harness finds no point in
  range where the pointer sees the enemy and the actor has no line of sight ("no point within range …"). This one is missing geometry
  at the Nettles Crossing site, kept separate from the spent pair. Open, not passed.
- **Fly-boundary pursuit and stop** (`s19-combat-spell-open`, both stacks): the placement could not bring the remainder to the cell's
  0.3 m and 0.03 m margins (left 1.016 m and 0.997 m at placement in `052148Z`; on Call of the Wild in `053122Z` the stop cell
  passed and the pursuit left 0.988 m). Open, not passed.
- **Party formation, destinations on** (`s22-formation-open`, both stacks, deterministic in all seven runs: `final-1` `200019Z`,
  `200400Z`, `final-3` `213420Z`, `final-k2` `004020Z`, `004407Z`, and `072357Z`, `072743Z`).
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
    `final-r2` (`073148Z`, `073533Z`).
  - `replace one` with destinations on fails in six of the seven runs (it passed once, Flight alone, `final-k2` `004020Z`).
  - Take (moving selection through an individual Stop and landing) is an intermittent on both stacks: it failed on Flight alone in
    `final-1` (`200019Z`; it passed in `final-3`, `final-k2` and `final-r2`) and on Call of the Wild in `final-r2`, in both
    `072743Z` and S18's `073533Z`. Each first failure is kept.
- **Direct reversal on the owner's walk** (`s18-walk-owner-open`, both stacks): the scenario no longer re-runs the descent-reversal
  samples (`WalkOwnerScenario`: "not run again; both samples listed as not shown"); the rule is covered by `NativeWalkOwnershipTests`.
  The newer passage scenario does show both reversals: "direct reversal: descent inTime" and "descent late" pass in `s20-passage` on
  both stacks in `final-k2` (`20261231T000717Z`, `001352Z`) and on Call of the Wild in `final-r2` (`065813Z`), within that
  scenario's scope (an airborne flyer reversed on the tavern doorway walk).
- **Leaving an area with flyers** (`s16-gather-open`, both stacks): every gameplay cell, including the exit through the game's own
  transition, passes, but the verdict fails because the harness's teardown observation throws on the world map (S20's record). The exit
  is credited here, not to `s20-passage`.
- **Controller climb check** (`s18-climb-checks-open`, both stacks): the lab cannot deliver controller input, so the controller cell
  never ran. Mouse and keys pass.
- **Controller passage** (`s17-pad-passage`, both stacks, `final-1` and `final-r2` `073940Z`, `074106Z`): identical to S17 Review
  14's runs; blocked since S17.
- **Arch turn indoors** (`s16-indoor`, both stacks): the arch turn is not shown.
- **Brain-off interruptions** (`s21-interrupt-open`, both stacks): the two cells with the flyer's AI off are not shown; the brain-on
  cells pass, and the two FINAL corrections have their own cells (`final-confirm-open`, `final-lock-open`).
- **Missing touchdown** (`s15-direct-open` with Call of the Wild, `final-1` only): the historic intermittent of S16 and S17; it
  passed in `final-k2` and `final-r2`.
- **Arch fight turn loss** (S20, Vordakai's arch): the first one or two turn-based fights after loading at the arch lose the flyer's
  turn; the cause is open. In `final-r2` on Flight alone (`065143Z`) the arch walk's setup and the in-time reversal's setup
  each lost the turn (`turnTakenBy` none, round 1 with no current unit), as in S20's `s20-6`; the reversal itself was not reached
  there, and it passed on Call of the Wild (`065813Z`) and on both stacks in `final-k2`.
- **The refusal under the throne-room chandelier** (`r01-throne-crossing`, both stacks, new in FINAL: the scenario last ran in S12).
  Its first runs (`final-r2` `081708Z`, `081759Z`) failed the climb to 5.5 m on a fixed 2 s wait; with the climb awaited
  (`final-r2b` `094018Z`, `094110Z`) the flyer reaches 5.50 m, and then the order across the bay at that height, which S12 refused
  with a red preview naming the chandelier, drew no preview at all within 0.9 s (empty label, neither allowed nor drawn refused).
  Nothing moved, nothing was charged and no order was given. Both attempts are used. Open: whether the preview is late or absent.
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

## Not supported

- **No unit outside the controllable party.** Enemies, summons and charmed units are never flown; S28's lab pilot is harness-only.
- **Rules not implemented:** falling damage (lab-only), Feather Fall, cover from height, and reach weapons and touch spells at height.
- **No valued campaign:** neither the candidate nor the experimental learned spells.
- **No Overland Flight across a save and load:** it is not qualified.
