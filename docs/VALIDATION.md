# Validation policy

Kingmaker Flight distinguishes seven kinds of evidence and never relabels one as another:

| Kind | What establishes it |
|---|---|
| Source inspection | Reading the decompiled installed game (kept locally, never committed). States what code would do. |
| Offline behavior | `scripts/Test.ps1`: product logic against fakes that model the native contract; asserts outcomes. |
| Loader binding | The product loads under Unity Mod Manager in the game copy and its entry points run. |
| Native API scenario | The runtime harness calls the product in the running game and observes engine state independently. |
| Window-message input | Key messages posted to the game's own window (`WM_KEYDOWN`/`WM_KEYUP`); recorded per scenario. |
| Real OS input | Operating-system input events (`SendInput`). Used only by historical Sprint 1 runs; current runs do not. |
| Cold load / persistence | A fresh game process reading a real save. Not claimed in Sprint 1. |

## Required gate

`scripts/Test.ps1` (controller gate `test`) on the exact committed candidate:

- repository hygiene (no binaries, saves, logs, personal or installed-game paths) and Info.json/loader-pin consistency;
- hash-pinned loader compile references (UnityModManager 0.31.1, Harmony12 1.2.0.1, `scripts/reference-pins.json`);
- the qualified game reference identity (`references/game-identity.json`), audited before the build and verified again
  on the exact game assemblies the compiler receives (`scripts/Assert-GameReferences.ps1`, recorded in the receipt);
  `GamePath.props` may set only the install directory;
- product and harness build with warnings as errors;
- the offline tests: flight-state logic and the harness's pure check and key-pairing rules (`tests/KingmakerFlight.Tests`);
- self-tests against disposable stand-ins: build-input identity (`tests/build`) and the native-run transaction rules
  (`tests/runtime`: the neutral reservation with separate-process contenders in both arrival orders and simultaneous
  arrivals, recovery admission and a lab alone; lock contention, live-launcher recovery refusal, interrupted-inventory
  recovery, linked or
  hard-linked paths, misdirected profiles, exact registry/file inventory comparison, owner changes preserved under a
  valid reservation (changed bytes survive, incident persists, run fails, clean control), stale
  runtime identity, verdicts for early errors and forced termination, the two third-party mod sources with their
  refusals, fixture file names and the physical location of a fixture master, the loaded mod stack against the staging
  receipt, and the gate's and the runner's refusals before any build or reservation).

## Native scenarios

### Sprint 16 playtest

Run each through the guarded gate with `-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, on Flight alone and with
`-WithMods CallOfTheWild`. Each certifies its own observations by named checks; results and run IDs are in
[the Sprint 16 evidence](evidence/s16/README.md). The baseline comparison runs the same harness on the 0.1.5 product source.

- `s16-orders-open` (owner items 6, 8, 1): destination controls and the pilot on, a Wings flyer on its acting turn. A drawn
  level offer clicked after a 2 px wobble and 4 cm floor offset commits on that click; a straight click after the arrival
  and a right-angle bend each commit once; the die fixed at 1, a 154° turn spends and moves nothing and leaves one combat
  log line; the same turn again is refused without a roll and explained once; a straight continuation flies; the next
  turn allows the sharp turn again. Every roll appears in the game's own Combat channel as often as Flight wrote it.
  The committed order shows the game's four-part indicator at its aerial endpoint, with no line ring and no floor
  pointer, gone after arrival; a walker's native pointer and the flyer's indicator are photographed at one camera pose.
- `s16-attack-open` (item 4): Acid Splash as the auto-use default attack, clicked through the game's unit click handler on
  an enemy outside its range: the flyer approaches to legal range at its height and the rulebook records one cast; in range
  on the next turn it casts without moving.
- `s16-indoor` (items 10, 9; tavern and Vordakai's Tomb loaded through the game's own area load): a Ctrl drag far above the
  indoor band stops at the flyer's headroom with a quiet label and reverses at once; the capped order flies without a
  clearance refusal; a climb key at the cap stops there; a level order through the tavern doorway (too narrow for the body
  at any hover) flies to the near side, lands and walks through; from 2.5 m on Vordakai's granted approach a level order
  descends before the arch, passes under it low and arrives.
- `s16-teleport-open` (item 5): the game's Dimension Door, cast by its own command, to a point on the same floor and to the
  largest floor change of at least 0.6 m within 16 m: one cast, the arrival at 2 m above the destination floor, then a
  legal height order.
- `s16-realtime-open` (item 7): real-time combat with pause against an enemy whose AI acts; the flyer stays airborne at
  entry, a real-time order flies, a paused order is replaced and only the final one runs, at least two 6 s rounds are judged
  with each roll logged once, a landing and a takeoff in combat, turn-based and back, and combat ending.
- `s16-winghit-open` (item 8): game damage rules on a Wings flyer under the pilot: a failed DC 10 check at 5 m drops it to
  1.952 m, a success holds, zero damage rolls nothing, one rule with two components rolls once, two rules roll twice, a
  failure at 0.5 m touches down, and the pilot off rolls nothing.
- `s16-bounce-open` (item 2): a measurement. Four steady level passes at 0.5 m and 3 m record per frame the floor, carrier,
  root, pelvis and spine; detrended peak-to-peak and RMS are reported for the body against the carrier and against its root.

**Continuation (Pro review of `629ee87`).** Run the protected no-launch preflight first:
`scripts/runtime/Test-NativePreflight.ps1 -Scenario <s> -GateLog evidence/s16/gate-<sha7>.txt [-WithMods CallOfTheWild] -WhatIf`
(with `-OwnerSnapshot "<the owner's confirmation>"` once, when the owner confirms saves made between sessions as their own).

- `-spell` variants of `s16-orders`, `s16-attack`, `s16-indoor`, `s16-teleport` and `s16-realtime` (R1): the owner's
  configuration, spell flight on and a Wizard's Fly (Call of the Wild's on that stack) on the wingless flyer, no Wings.
  The orders variant also checks the spell's parts in a roll's combat log tooltip.
- `s16-configs-open` (R1, Call of the Wild): an ordinary level click on one click for a Fly-spell flyer with the pilot off,
  on the original controls, and a Wings flyer on defaults; with Wings and Fly both present, a hit on the spell-bound flyer
  rolls nothing.
- `s16-attack-indoor` and `-spell` (R2, item 4; capital tavern): Acid Splash on an out-of-range enemy at 0.5 m, at the
  indoor limit (climbed with the key) and through the low doorway: legal range and one cast, or one reason; movement spent
  beyond the move and the cast's own 20 ft is a reported descent or landing. `s16-attack-open` keeps the outdoor cell.
- `s16-passage-turn` and `-off` (R8; tavern): the pictured start already in the doorway; in turn-based combat an order
  through the doorway charged what it was quoted, a Stop, a redirect and an unaffordable plan.
- `s16-indoor` now also expects the Vordakai order to climb back after the arch, and records the door's clip.
- `s16-teleport-open` (R16) adds the arrival height pinned in the game's own point targeting (Ctrl+wheel, then an exact
  pin), Escape, the 3D range limit, Shift by its blueprint (absent from the Flight-alone library) and, on Wings, Dimension
  Door's party form with an airborne companion.
- `s16-realtime-open` (R10, R13) judges the order where it ends (the party AI may then take the idle flyer, as it does a
  walker, recorded with a walker control), and adds the flyer's own attack and spell, a Stop, a wing hit (Wings) and the
  spell's expiry and dispel (spell); `s13-fly-realtime-open` is retired.
- `s16-gather` (R17; tavern): two flyers and a walker on defaults: an ordinary doorway starts no gather, an exit cancelled
  while converging transitions nothing, and an exit carried out has the flyers low before everyone is gathered.

**Continuation 2 (Pro review of `ffa52ae`).** One matrix on one frozen commit, product and harness together.

- `s16-teleport-open` now chooses the arrival height by a raw Ctrl press and mouse motion read through Flight's own input
  path (no injected floor point, wheel or height setter), clicks where the pointer ended, pauses 10 s from the delivery's
  start, binds the 3D range limit, casts Shift with its resource where its blueprint exists, and checks that a scripted
  placement is not followed as a teleport. `s16-indoor` adds a Dimension Door pinned above the tavern's ceiling and a
  level order at the indoor limit across a sill; its doorway landing is paused 10 s.
- `s16-realtime-open` judges the paused order after its commit and leg (the first order never ran) and times the
  CONTROLS example in game seconds against a level order of its price, pilot on and off. `s16-orders-open` adds a sharp
  turn failed in turn-based combat and refused in real time until a round completes.
- `s16-attack-indoor-cap` (and `-spell`) runs the cap cell and a doorway approach from the indoor limit (held for a
  descent, paused 10 s inside the hold) from a fresh load; the doorway cell at 0.5 m counts a stop only with a reason and a
  next action that succeeds. `s16-attack-cells-open`: an explicit cast,
  Stop, a moving enemy, no movement left, the flyer's weapon, the target's death and a grounded caster.
- `s16-gather-open`: two flyers and a walker at the outdoor area's exit under open sky.
- `s16-passage-turn` runs its redirect and unaffordable cells on the flyer's own turn and redirects during the flight
  stage; `-off` adds the sill in turn-based combat. `s16-indoor` adds the arch in turn-based combat. `s16-configs-open`
  switches the pilot only out of combat (two fights), records the defaults click without counting it (the game's own
  turn-based move follows its path display for the real mouse) and times the real-time pace with the pilot off.
- The older cells drive input as Flight reads it since 0.1.5 and wait on game time (the protected descent, floor, S15
  formation, pad and turn scenarios); the hover reader expects the planned course under the chandelier.
- Continuation 2 added after the review: `s16-passage-turn` ends with "passage stop landing" (Stop during the landing
  stage lands where the flyer is, starts no walk and names the player's Stop); `s16-bounce-open` adds "bounce steady" (the
  body within 6 cm peak to peak of the carrier on every pass); every Sprint 16 check was run against the 0.1.5 product and
  each one still passing there names a behaviour 0.1.5 already had. The frozen matrix's results, the acceptance cases and
  the status by owner item are in the evidence. S2-1 made 21 checks able to fail.

### Sprint 17 qualification

- `s17-lifecycle` (S17-1; tavern, out of combat): the pictured planned course started afresh for each event, fired in a
  named stage. Kept: a selection change and a pause during the walk (nothing moves while paused), the Wings turned off
  during the landing. Ended: combat starting during the walk (the walk stops), Flight disabled during the walk (it stops;
  enabled again, Flight is active), the character falling unconscious during the walk (no walk ordered again).
- `s17-cost-open` (S17-5): 10 s windows grounded idle, hovering idle at 2 m and flying destination orders, each with
  Flight's per-system cost (its lab-only sample, closed otherwise) and the game's frame time, 95th percentile and
  collections. Two rules, no time budget (the earlier 0.05 ms bar is withdrawn; time is reported per system): hovering
  idle, the readout allocates nothing while its text is unchanged (`cost readout`: no line built again with the same text
  and no join while the text stays, by the product's lab counters), and no answer that cannot have changed is worked out
  again (`cost hover repeats`: no route or preview request). Heap bytes are reported, not judged: the counter steps in
  4–8 KB chunks charged to whichever system was running (the frozen Sprint 17 passes).
- Harness corrections carried into the Sprint 16 scenarios: the lockout cell selects the flyer alone after the switch to
  real time; the configs pilot-off cell takes off on the spell; the gather exit cells wait for their takeoff and report it
  (`gather exit setup`); the attack cells record the no-movement click on the ground for comparison.

Not covered by a run: the remaining B2 controls (a locked and a reopened door, an uneven sill, a truly impassable path,
the palace chandelier, Vordakai's wrong floor, the pictured dungeon corridor), the arch in turn-based combat, the pelvis on
a tiled floor, a scripted relocation (left to the game by code), a physical controller, and visual judgement. These are
listed with the owner checks in the evidence.

### Sprint 15 movement

Use `s15-direct-open` and `s15-formation-open` through the guarded gate on the isolated fast-start fixture, first on Flight alone and then with the pinned Call of the Wild. Record the product and harness hashes for each run. The first case uses Wings with the pilot off. The second turns on Spell flight for a Wizard cast, keeps the caster walking and repeats the order with destination controls off and on. Compare the same scene on the pre-formation and post-formation builds.

For the acting turn use `s15-turn-wings-open`, `s15-turn-wings-pilot-open`, `s15-turn-spell-open` and `s15-turn-spell-pilot-open`. Start at a staged 1.25 m, rise to 3.50 m and 4 m, then land. Each step must have an intermediate mechanical and rendered sample, a continuous native movement balance and exactly one settlement. Pilot rolls are fixed at 20 in the harness. Spell cases enable the player option and cast before setup.

Use `s15-pose-open` for the melee character and Wizard, each with a Wings source at 0.5 m. This case enables Spell flight for a real cast. The camera follows a side and an oblique course and records the rendered spine inclination, upper-arm angles, step distance and view displacement. Check actual costume and weapon visibility in the frames. Compare with an identical harness on the earlier product, retaining any expected failure of the travel lean check on that product.

The all-options-off opening of `s15-direct-open` starts a native player move, checks both ground-marker flags and reads the three rendered lines. Pause while underway, reverse and check for zero commands and searches before resume. With destination controls on, require a 36-sample sweep without speculative requests. The harness substitutes world-only samples inside the native pointer tick and selection box. During each height edit the harness injects a wheel step before and during Ctrl, checks that Flight leaves the native mouse zoom method unpatched and records the pinned height before and after. This does not deliver a wheel event to the camera. The short stroke is three pixels. A five-pixel stroke must enter native drag, with selection changed while held. A separate mixed take in `s15-formation-open` uses a full box, an already-moving flyer, two redirects, an interrupted climb and landing. The harness also calls the resolved ground handler directly. Retain the moving clips and the actual per-actor coordinates.

Use `s15-pad-open` with an unlinked character and Wings. Inspect panel takeoff, the staged 1.37 m hover, a tap to 2.37 m with destinations off and a hold to 2.47 m with destinations on. Check neutral input, stationary preview, a single level move and touchdown. Button and stick data are injected at Rewired reads. A physical controller has not been exercised by this procedure.

For the [second PR #42 correction pass](evidence/s15/REVIEW2.md), pass `-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` explicitly in every run. First use the verified release product and compatible comparison harness, then the corrected product on Flight alone and with `-WithMods CallOfTheWild`. Preserve each failed attempt separately. Check restored copy, protected inventory, lock, journal and reservation after every run.

- `s15-direct-open` delays recognition of one Wings activation. Interrupt before submission and after submission. Exercise a real replacement walk and the game's temporary prediction list.
- The four `s15-turn-*` cells include a separate reversal turn. Wings runs with destinations off and spell with destinations on. Require both delayed replies and one accepted redirect at or below the reviewed ceiling. Check the DC 20 reversal with pilot enabled. Keep the `reversal.gif` and `turn.gif` takes together in the private lab.
- Read the moving climb budget at start, handoff and the final walking tick before keys or landing. Reconcile TimeMoved and bends once across any shared frame. Verify the scripted debit separately. Check the low landing after a competing debit on Wings and a speed change on Wings with pilot.
- `s15-pad-open` keeps the console UI loaded for both exploration and paid turns. Require a settled stick during travel, a delayed answer after Stop, a D-pad column following more than half a metre of travel, a paid edit before and during pause and unpaused Y/Triangle in both directions. The physical assessment uses the [practice sheet](evidence/s15/PRACTICE-R3.md).
- For [Review 3](evidence/s15/REVIEW3.md), pair the Wings turns in `s15-pad-open` and `s15-turn-wings-open`. Reverse both 2 → 4 m and 4 → 2 m orders while moving. Use D-pad alone and a fixed Ctrl mark 3 m away. Require the first price to rise, the second to hold, zero charge during review and exactly one settlement per order. Record the two callback delays on the Ctrl route.
- In `s15-turn-wings-open` start three more turns with an ordinary level click from rest and both options off. Require the original native command and zero Flight legs before the Ctrl edit. Compare a matching response in time, one delivered after the deadline and a request the agent did not take. The harness moves the individual deadline to simulate a long frame. The untaken case clears the pending path before polling and delivers the callback only after that poll. Preserve `inTime.gif`, `late.gif` and `untaken.gif` privately. A timeout must release the old walk without retry, roll, renewal or new order.

Use [the save chains](SAVE-LIFECYCLE.md#sprint-15-restart-trials) for the 1.37 m cold hover, high passage refusal, low retry and independent shared spell recovery. For [the shared spell cases](evidence/s15/INVENTORY.md#mass-fly), use `s15-mass-baseline-open` on the provider stack, then `s15-mass-open`, `s15-mass-dispel-open` and `s15-mass-turn-open` on each stack. The last case must show B climbing, A paying only to the interruption and B descending on a later turn. The interruption uses a targeted native rule with the check disabled. Report this separately from a cast. For [Glitterdust](evidence/s15/RESEARCH.md#glitterdust), run `s15-dust-open` and retain both the selected and resolved origins.

Use `s15-mass-formation-open` with the same cast setup on each stack. The harness calls the resolved ground handler, changes selection to the caster after the second order, reselects the group for Stop and issues a third order. Inspect both clips alongside the six samples per setting. Each member must actually reverse course and reach an independent slot after Stop. Check both original bindings and heights throughout. The caster stays on foot. Follow, slopes and indoor group clearance require separate runs.

These instructions specify intended measurements. Only a completed guarded run can establish in-game behavior. Record physical selection, edge scrolling, zoom, cursor stability, pad delivery and visual judgment separately. Keep failed runs. Earlier input tests below describe their original products. In particular the wheel, pointer suppression, immediate vertical completion and refused landing expectations in historical scenarios are superseded by [the Sprint 15 playtest](CONTROLS.md#direct-flight-in-sprint-15).

`scripts/runtime/Invoke-NativeScenario.ps1 -Scenario <name>` runs one scenario as an owned transaction; the controller
gate `native` (`scripts/runtime/Invoke-NativeGate.ps1 -Scenario <name> [-Fixture <file name>] [-WithMods CallOfTheWild]`)
builds the candidate, runs it and prints a compact review-evidence record (stage observations, writer trace, hold,
reach sweep, stills, input, teardown, runtime identity, restoration) into the gate log. The gate runs any scenario the
verdict has required checks for, except the supervised fixture tool, and fails a run that did not load the requested
fixture or did not stage exactly the requested third-party mods.

- **Target:** only the disposable full game copy at `<lab>\game-copy\PathfinderKingmaker`, prepared by
  `scripts/runtime/Initialize-GameCopy.ps1`, launched directly (never through Steam, which would start the owner's
  installed game). The copy must be physically separate: inside the lab, no links or junctions on its path or under its
  Mods folder, a different directory object from the owner's installation, and no hard-linked key files.
- **Profile isolation (two layers):** the copy's Unity company identity is `KMFlightTest` in both of Unity's identity
  sources (`globalgamemanagers`: persistent-data path and PlayerPrefs registry key; `app.info`: player log path), the
  launcher refuses a copy without both, and `-logFile` sends the player log into the run's evidence folder. Inside the
  process the test-only harness redirects the game's persistent-data root, saves and area cache to a run-owned profile
  (which must be inside the lab, link-free and outside the owner's data), blocks Steam remote-storage replication (whose
  local mirror is shared with the owner's install), and fails closed if Unity's persistent-data or log path resolves into
  the owner's profile. Ordinary scenarios cannot save. The supervised fixture tool and the
  [dedicated persistence trials](#sprint-12-save-trials) have separate, fixed permissions inside their run profiles. (Sprint 1 found the `app.info` log path the hard way: one early run overwrote the
  owner's player log before it was stopped; see `docs/evidence/S01-A-NATIVE.md`.)
- **Third-party mods (Sprint 05):** `-WithMods CallOfTheWild` copies the mod's folder into the copy's Mods beside Flight.
  The source is the lab's own folder for the mod, `<lab>\third-party-mods\CallOfTheWild`, when the lab keeps one (unpacked
  by hand from the mod's released archive, for a machine whose owner installation does not hold the mod), otherwise the
  owner's installed `Mods\CallOfTheWild`. A lab folder that exists is the source even when it fails a check; it never
  falls back to the owner's installation. The source is only read: no link may be on its path or below it. The copy goes
  file by file with exclusive creates, and is verified against the source by path, size and SHA-256. The run summary
  records where the mod was read from, its id, version, assembly and settings hashes, and the request passes that receipt
  to the harness. In every scenario the harness records the mods the loader actually loaded (`modStack`), and the run's
  verdict compares that with the staging receipt: exactly Flight, its harness and the staged mods, each staged mod active
  at the staged version with the staged assembly's bytes. A mod that was copied but did not load, or any further mod,
  fails the run, with or without `-WithMods`. The S05 scenarios also assert it as a check of their own. Restoration
  empties the copy's Mods as for Flight's own files. The fixture tool refuses `-WithMods`.
- **Exclusive ownership:** every runtime operation (scenario, copy preparation, recovery) first acquires the neutral
  Kingmaker native-test reservation (`docs/NATIVE-RESERVATION.md`: a lease record under `%ProgramData%` written only
  under the `Global\KingmakerNativeTest.Reservation.v1` mutex), then takes `<lab>\runtime-state\flight-runtime.lock`
  and keeps it open and unshared; only then does it check contention and interrupted runs, refusing before any
  mutation. The reservation is held across baseline reads, inventory, staging, launch, the run, restoration and final
  verification, including the periods without a game process, and released last; while a run stays unresolved (its
  journal remains) the reservation stays too. Each run records whether it released its lock and reservation, and the
  native gate fails a run that did not. Exclusion against another lab holds only where that lab's entrypoints
  implement the same protocol; entrypoints that do not are nonparticipating and must not be used during a Flight run
  (Flight's own preparation, scenario and recovery entrypoints implement it; no sibling lab entrypoint is known to
  participate, so Flight native evidence is serialized Flight-only operation: sibling native launchers, recovery commands
  and process-spawning suites are not used during Flight transactions, coordinated by agreement between the sessions). In addition, Flight still
  refuses on any game or loader process other than its own and on a present sibling lock file (optional checks; a
  missing sibling lab is the normal standalone configuration), at entry, immediately before launch, every two seconds
  while its game runs and before restoration compares owner state; losing the reservation counts as contention. Any
  contention ends the run and fails its verdict.
- **Recovery and journal:** recovery adopts only Flight's own reservation whose launcher is gone (never another lab's,
  never a live holder's, never an unreadable record), refuses while a live launcher still holds the lock, adopts a
  stale lock otherwise, releases the reservation only after confirmed restoration, and acts on the journal's last
  completed phase (a run interrupted during its inventory changed nothing). Journal
  updates are written to a temporary file and swapped in with `File.Replace`; an interrupted swap leaves a `.tmp` or
  `.bak` that recovery still reads. Removal deletes the stale generations before the authoritative journal. A run
  stranded without its loader baseline is recovered with `-RecoverOnly -ReestablishParamsBaseline` (supervised).
- **Identity at launch:** the executable, game assembly, loader, Harmony12, app ID and identity files are measured from
  the copy at launch; the game assembly must be the qualified build; the staged product, its manifest and the harness
  must be byte-identical to the clean build receipt of the current commit.
- **Proof, every run:** the owner's profile tree, `HKCU\Software\Owlcat Games\Pathfinder Kingmaker`, the Steam
  remote-storage mirror for app 640820 and the live installation's Mods/loader/root files are inventoried before and
  after and compared exactly (same lines, same order); Steam accounts and their app 640820 mirrors are enumerated at
  each inventory, so a mirror created during a run is a difference. Small owner profile files are byte-copied first.
  An app mirror that is absent and a Steam account that is absent are the same state. Any difference is a leak and
  fails the run. **Flight never writes the owner's files**, not even while it still holds a valid reservation: an
  unexpected difference may be the owner's or another program's legitimate change, so it is preserved, not repaired.
  The first incident record (written once, never replaced, consulted by every recovery) and the journal's leak entry
  are persisted, then the current bytes of each changed small profile file are snapshotted into the run's evidence
  (`owner-snapshot-<stamp>/`, with sizes, hashes and changed lines in `owner-difference.json`) beside the pre-run
  byte copies; the leak verdict survives any interruption and any journal generation; later comparisons are recorded
  separately. Cleanup continues only for Flight-owned resources (the copy's Mods and loader settings). After a leak
  the journal and reservation stay (no new run starts) and the native gate starts no further scenario; recovery
  removes the journal only when the owner's state again equals the baseline or a supervisor, having inspected the
  preserved difference, runs `-RecoverOnly -AcceptOwnerDifference` (recorded; the leak verdict and incident remain). The copy's Mods folder is
  emptied and its loader settings (`Params.xml`) are restored to the baseline recorded at preparation; a run refuses
  to start without that baseline before it writes a journal or stages anything.
- **Destinations:** every directory and file the preparation, staging and restoration write (the copy's data, loader,
  identity files, Mods; the run profile's `Saved Games` and `Areas`) must physically resolve inside its root after every
  link, junction or mount point and, if it is a file, must not be hard-linked; a new copy's destination is checked
  before the first byte is copied, a copy is created only into a fresh directory (a partial copy is refused) and the
  finished tree must contain no link. Run evidence, profile and backup directories must not exist before the run. The
  harness requires the profile to be exactly `<lab of the launched copy>\runtime-profiles\<runId>` and refuses linked
  profile children.
- **Deadlines:** the launcher gives the harness an absolute deadline that reserves two minutes before the launcher's
  own timeout for the harness teardown and the game's exit; timeouts under six minutes are refused. `s01a-deadline`
  proves expiry natively: airborne after a confirmed takeoff, the host's deadline stops the scenario, records the
  product's records and the carrier at expiry, and the teardown releases the unit before the outer cutoff.
- **Teardown:** on success, error or timeout the harness first undoes only what is attributable to it or the product:
  the product's own release for product-owned altitude, its own temporary carrier write, a pause it caused, a loader
  toggle it made, its own patches; it never clears foreign or pre-existing state. Pause and loader activation are
  restored to the values captured before the harness first changed them. The product landing is always attempted,
  independently of optional reads, which are confined to the step that needs them. After an unload callback that was
  not confirmed, the first callback's own outcome is preserved and the product's state is measured: inactive with its
  host still running is a refused, pending unload (activation is not restored; the pending landing gets the bounded
  wait on the product's own host, then the unload is settled with a second callback and the product must end inactive
  with its host stopped); inactive with the host stopped is a completed shutdown; still active means the callback had no
  effect (activation is restored as usual). It then waits (bounded) for pending releases and measures the outcome;
  diagnostics before cleanup are best effort.
- **Verdict:** a run passes only with the expected scenario outcome, every check passed, a successful error-free
  teardown (carrier exactly 0, entity on its surface, view on the entity, no product record), a game that exited by
  itself with code 0, no contention, a clean restoration, and every mission-critical check of the scenario present by
  name and passed (an omitted check fails like a failed one); `s01a-elevation` also needs its before, raised, 6 m and
  restored stills non-empty, a recognized window-input outcome (`pass`, or the documented zero-event `not_run` with its
  reason; a missing record or an unknown status fails), and writer evidence from the persisted trace for takeoff, sweep,
  the return to 3 m and landing (only the product's placement; the sweep needs at least one product placement per
  accepted altitude change: all nine labelled altitudes, or more if the harness recorded more accepted changes) and an
  idle hold with no writer at all; its required checks include the handoff-acquisition precondition and the unmarked
  same-value handoff with its ordinary-landing control, two further foreign assignments of exactly the product's carrier
  bits (a copy-back of the carrier's own value, and an independent write of the marked bits), each of which the
  product's setter hook must observe, and the product's carrier-write hook reported ready (setter prefix installed,
  inlining verifiably disabled). For the two exact-bit writes, admission is checked again in the same frame, before
  the product's next tick, and must refuse because the unit is no longer owned, with no pit part attached, the carrier
  still exactly the foreign bits and no product placement. After the successful second unload,
  the product's hook must be confirmed absent, with flight unavailable. Two nested stages put the harness's own
  setter prefix after the product's (Priority.Last; the recorded patch order shows it): at the product's marked 3 m,
  a climb to 5 m and a landing each have the callback copy the marked 3 m back from inside the product's setter call,
  before its store. The final carrier must hold exactly `0x40400001`, with the product's store withheld once, no
  success, no placement, nothing owned, and the same bits after a later landing request and a tick. The handoff stages are admitted only when, read in the same
  frame before the harness claims or writes anything, the product owns the unit at exactly 3 m, the live carrier holds
  exactly the product's marked bits for 3 m (`0x40400001`; a plain 3 m or any nearby value is another writer's and is
  refused), no supported native writer is active and no pit part is present (the pit stage also needs the pause in
  effect); a refusal is recorded with its reason, fails the required precondition and leaves the carrier, parts and
  placement untouched. Every scenario
  also needs a complete in-process isolation record whose values match the launcher's destinations (Unity's profile
  exactly the test profile, the player log inside the run evidence, saves and area cache inside the run profile, the
  saves-storage upload off and the Steam replicator blocked). The run summary is written as `pending_release` (never a
  pass) until the transaction has confirmed releasing its lock and reservation, and only then as `final`; preparation
  and recovery also fail when their release is not confirmed. `s01a-teardown` deliberately aborts right
  after a confirmed takeoff with the next diagnostic read and the next ownership-count read armed to fail, and passes
  only when both exact injected failures were observed, the product landing still ran and the teardown left the unit
  grounded and released. `s01a-deadline` passes only with the host's deadline stop, an airborne product record at
  expiry and a grounded teardown. `s01a-unload-interrupt` takes off, obstructs the product's placement, invokes the
  loader's registered unload callback (which must refuse with the release pending, the product inactive and its host
  running) and aborts at once; it passes only when teardown preserved the refusal, classified the state as a pending
  unload, the pending landing finished on the product's host, a second callback returned true and the product ended
  inactive with its host stopped, the unit grounded and released. The full two-callback unload in `s01a-elevation`
  remains its control.
- **`s01b-controls` (PR B):** the player's controls on the selected flyer. PageUp (takeoff to 0.5 m, the minimum
  airborne height; climb to 1.5 m), PageDown (back to 0.5 m) and End (land) are window messages
  (`WM_KEYDOWN`/`WM_KEYUP` with the extended-key flag posted to the game's own window; not operating-system input)
  under one per-press rule: a complete key-down/key-up pair to the game's window and process, the foreground observed
  at dispatch (checked, and requested from the game's own window only, before each press; a press is withheld without
  it), exactly one handling by the product's controls, and
  the expected state measured afterwards (each altitude step: carrier, entity above its surface, owned altitude, view
  on entity; End: carrier 0, entity on its surface, nothing owned). Once a press does not pass, no further key is sent
  and the sequence finishes through the API-driven control path (`FlightApi.Command`), labelled `api`. The route
  decision (`ControlSequence`, shared with the offline tests) runs a command once through the API after a press with
  known zero dispatch (withheld, or nothing posted), and after a dispatched press only when nothing handled it and its
  state was not reached (a partly delivered key the game acted on never runs twice); each step records its actual
  route and measured state, and `apiCommands` names only the commands the API ran. The aggregate window-input result
  is decided after End: `pass` only when all four presses passed, `not_run` only when no key event was dispatched at
  all (every command then ran through the API, and the verdict refuses a `not_run` record with a step that did not),
  otherwise `fail` (a partial or mixed sequence, such as three passes and a withheld End, never passes); the verdict
  re-checks the persisted per-press fields. Then the API path alone (ascend to 1.5 m, descend to 0.5 m) and the
  altitude readout's drawn line. The remaining stages keep the heights they were built at: the flyer is brought to 3 m
  by an explicit altitude (measured at 0.5 m before and at 3 m after), then a short native move order while airborne
  sampled on every frame (height above the ground under the entity within 0.15 m of the carrier height, carrier
  unchanged, owned throughout, stopped near its target), descent to the 0.5 m minimum (3, 2, 1, then the last step cut
  short) and the refusal below it, landing and a grounded move afterwards; stills `b01-before` ... `b05-landed` are
  required. Combat restriction and non-party refusal are offline-tested only.
- **S02 encounter scenarios** (Sprint 2, native turn-based combat). `s02-survey` is read-only: it records the
  loaded area and how open it is around the party, the turn-based setting, the party's weapons and speeds, and the
  identities of the candidate enemy and ground-hazard blueprints. `s02-reach` spawns a kobold melee warrior 1.2 m from
  the flyer and a kobold ranged fighter about 9 m away, with their AI paused so the harness issues each attack on the
  attacker's own turn. The flyer takes off to 3 m before combat; turn-based combat must start with it still airborne.
  Six named cases run in any initiative order (`ReachProgress`): the three low cases at 3 m, then the flyer's climb to
  5 m on its own turn (accepted and measured), then the three high cases.
  - **Made:** the command finished and a complete attack rule of that attacker on that target fired, with the expected
    weapon kind and within the weapon's reach by the engine's distance. A miss on the dice is still an attack.
  - **Refused:** exactly one product refusal for that attacker, target and command object, no attack rule of the pair,
    the command interrupted, and under 0.1 m of horizontal movement sampled every frame of the command.
  - **Expected outcomes:** at 3 m all three attacks are made; at 5 m both melee attacks are refused and the ranged
    attack is still made. The party flyer's refusal must appear on the player's display; the enemy's must not.

  `s02-movement` judges every altitude command by the product's structured outcome (accepted, altitudes before and
  after, movement charged) and by the engine's own debit of the turn's remaining movement.
  - On the flyer's first turn, still on the ground: with less than the takeoff's 0.5 m of movement left (a test-only
    adjustment of the engine's budget field, undone in the same frame), the ordinary takeoff is refused atomically:
    nothing charged, the turn's movement and the engine's move cooldown unchanged, the carrier 0, nothing owned and no
    carrier write. Then takeoff 0 to 0.5 m (the minimum airborne height), climb 0.5 to 1.5 m and descend 1.5 to 0.5 m,
    each measured and charged its metres. Then an unaffordable climb at 0.5 m is refused with nothing charged or
    changed.
  - On another unit's turn, with the flyer airborne at 0.5 m: a climb is refused with altitude and budget unchanged.
    Grease, the pinned area blueprint, is spawned between the airborne flyer and the grounded ally: the ally must be
    inside and the flyer excluded (membership follows Flight's airborne state, not the altitude). Saving throws caused
    by the hazard are recorded but not required (membership is the claim).
  - On the flyer's next turn: an ordinary landing is charged 0.5 m and leaves it grounded and released, and inside the
    hazard.

  The encounter (enemies, raised hit points, the turn-based setting, the hazard) is removed at teardown.
- **Takeoff height in the earlier scenarios (Sprint 06).** The player's ordinary takeoff (the Wings icon, PageUp, the
  panel's Take off, the gamepad's D-pad up) goes to the minimum airborne height, 0.5 m, and every scenario that takes
  off that way asserts it there, with its cost: free out of combat, 0.5 m of movement in turn-based combat. Stages
  that were built at 3 m keep their checks: once the takeoff is measured at 0.5 m, the flyer is brought to 3 m by an
  explicit altitude through the product's public call (free out of combat, charged its 2.5 m on the flyer's own turn),
  measured there and recorded (`s01b-controls` before its airborne move, `s04-ui-panel` and `s04-gamepad` after their
  takeoff, `s05-toolbar` in its combat stage, `s05-aim` and `s05-transition` at setup). The source scenarios
  (`s03-source-play`, `s05-source-stack`, `s05-source-diagnose`) need no more height and run at 0.5 m throughout.
  Scenarios that take off with an explicit altitude (`s01a-*`, `s02-reach`, `s02-encounter`) are unchanged.
- **`s06-takeoff` (Sprint 06, run as `s06-takeoff-open`):** the ordinary takeoff by the Wings icon and by the key
  command, at 0.5 m and at its cost. (The panel's and the gamepad's takeoff are measured at 0.5 m out of combat in
  `s04-ui-panel` and `s04-gamepad`; their grounded takeoff in turn-based combat is the same `FlightApi.ExecuteTo` order
  and is covered offline only.) One flyer with the vanilla Red Wings (granted in the isolated copy, the developer override off) and its Wings
  icon on the action bar; clicks and hovers are the UGUI events of `s05-toolbar`, and the key path is the controls' own
  command (key delivery is `s01b-controls`).
  - Out of combat: the icon's drawn hint offers a takeoff to 0.5 m, free; the click takes off to exactly 0.5 m (carrier,
    entity above its surface, owned altitude); the next hint offers the landing from 0.5 m and the click lands. The key
    command takes off to 0.5 m, climbs to 1.5 m, descends to 0.5 m, is refused below it and lands, each step judged by
    the product's structured outcome (free, out of combat) and the measured state. With the Wings toggled off, the hint
    offers the takeoff that turns them on, and one click turns them on and takes off to 0.5 m.
  - In native turn-based combat on the flyer's own turn: the icon's hint shows the takeoff costing 0.5 m (1.6 ft) and the
    click spends exactly that, by the turn's movement left and by the engine's move cooldown; the key command lands
    and takes off again, each charged 0.5 m by the product's outcome and by the engine's same-frame debit; the icon's
    hint shows the landing's 0.5 m and the click spends it.
  - On the same turn, grounded, with 0.25 m of movement left: the icon's hint shows the takeoff refused, and the click
    and the key command are each refused with nothing charged or changed (the turn's movement and the engine's move
    cooldown exactly as before, the carrier 0, the entity on its surface, nothing owned, no carrier write, the Wings
    still on). The movement is withheld by a test-only adjustment of the engine's budget field and given back within
    the same frame, so the hint there is the product's hint for the next click, read directly, not a drawn frame.
    Neither refusal may place the flyer: the entity's and the view's positions are compared exactly and the writer
    trace's stage for the two orders must be empty (`s02-movement` checks its refusal the same way).
  - With 0.75 m of movement left (more than the takeoff's 0.5 m, a quarter of the old 3 m): the key command's takeoff is
    accepted to 0.5 m and spends 0.5 m.
- **`s06-aim-marker` (Sprint 06, PR C; run as `s06-aim-marker-open`):** how an aimed destination is drawn. Input tier as in
  `s05-aim` (injected gesture reads; no physical mouse). What is drawn is read twice: from the marker's own state
  (`FlightApi.AimFootprint`, `AimEndpoint`, `AimDrawnRefused`, `AimOrderMarker`) and from the line renderers themselves
  (`AimPreviewLive`, `AimOrderMarkerLive`, `AimRouteLineLive`: each line's point count while it is active and enabled,
  the rings' centres, the vertical cue's ends, the route line's points), so a renderer switched off or a marker left on
  after its aim ended fails the check. Stills are for the eye.
  - Out of combat: the footprint is on the pinned ground point, the primary marker is above it at the chosen height, the
    label is beside the marker and wholly on screen, and the route line has no points, while the route is found and the
    order quoted. The committed order keeps its confirmation marker at the aerial endpoint on every sample while it is
    carried out and loses it when it is over. Around a natural gap in the navmesh the hidden route of several points is
    flown to within 0.5 m. A point without a route is drawn refused, still with no route line, and the refused click
    confirms nothing. Releasing Ctrl and Escape remove everything. A height change alone is confirmed at its endpoint,
    and the game's Stop removes that confirmation in the same call. Selecting another character removes the confirmation
    at once while the order goes on.
  - In native turn-based combat: the route line follows the route found point for point, the label carries the cost, and
    the committed order spends no more than its quote.
  - `s05-transition` additionally requires that the area unload removed the confirmation marker and destroyed every
    preview object: by the product's own reading inside the unload, and by looking for the object in the scene afterwards.
- **`s06-exact-budget` (Sprint 06, owner review of PR C; run as `s06-exact-budget-open`):** a combined order approved
  with exactly its displayed total either completes within that total or is refused before it starts. In native
  turn-based combat on the flyer's turn, nine orders (a straight route of about 3 m and a 1 m height change each, aimed
  and committed by the injected gesture) are each given exactly the displayed total of movement (to 0.2 mm, through the
  engine's move cooldown). Three run as they come: each must arrive at its point and height with no more than the
  displayed total charged. Four have their walk made to have cost more than the previewed route, by 5 mm, 7.4 mm (the
  excess of run 20261210T025517Z), 30 mm and 49 mm: the walk is the game's own, and in the instant the product's arrival
  entry is called (a prefix on `FlightApi.ExecuteTo`, test instrumentation) the turn's movement left is set to what
  such a walk would have left; each must complete its height change, settled against the approval
  (`FlightApi.LastSettlement`), with exactly the displayed total charged. One has its walk made 5 cm more than its
  bound (5 cm for each straight piece of its route) over its route: nothing may be settled, the ordinary rule decides,
  and the height change must be refused for the movement left, the height and the movement left unchanged by the
  refusal. One
  more runs as it comes while the game's own click prediction is run on the flyer on its way: the harness makes and
  disposes the game's `UnitCommands.Temporary` for it, which puts a temporary command list in the flyer's place and
  interrupts it, as the turn-based controller does whenever the acting character is idle and the pointer has moved
  (`TurnController.UpdateActionPredictions`). Flight once took those calls for the player's Stop (run
  20261210T164909Z: between two segments of a route the order was dropped, the move made and the climb not). The order
  must complete, with the calls counted as not the flyer's own (`FlightApi.AimForeignListCalls`). The turn is given the
  displayed total of the aim that is clicked, while that aim is held, and each order's approval must be for the route
  and total that aim showed. The scenario is run three times on each stack for a qualification. The offline regressions are in `AimPlanTests`, on the
  same arrival path the product uses (`ApprovedOrder.Arrive`): the numbers of run 20261210T025517Z with and without
  the approval, the bound for one piece and for six (run 20261210T180535Z), beyond the bound with and without movement
  to spare, a height change smaller than the excess, a speed changed on the way, and the route measured from the flyer.
- **`s06-aim-handover` (Sprint 06, second owner review of PR C; run as `s06-aim-handover-open`):** what a click
  approves, whose the pointer is while its route is checked again, and where the hints are. Native turn-based combat on
  the flyer's turn at 3.0 m, the gesture injected. The route check's answer is withheld on purpose by a prefix on the
  product's acceptance of a finished search (`FlightAim.Accept`, test instrumentation); the game's ordinary ground click
  is a player move for the flyer, a `UnitMoveTo` created by the player and run on the character's commands, on a
  straight forced path to the test's point (in turn-based combat the handler, its formation step and a plain player
  move all follow the game's prediction for the desktop's real pointer, which is not the test's point); a "drifting"
  flyer has its position set, as the game's teleport sets it. Required:
  - with the button and Ctrl up, the pointer's tick is not held on any frame of the wait while the click is still
    waiting; the game's ground click then walks the character to its point (it must reach it and stop) and cancels the
    waiting order, of which nothing is dispatched afterwards, and after that click the product asks the pathfinder for
    nothing more (its route requests are counted by a postfix on its own request). The same again with the click's
    search first taken over on the agent and asked again before the game's click, and with the newer order's search
    started on the agent in the step of the game's click, before Flight's next frame (third owner review: a repeat
    after the click would take the place of the newer order's own search); with nothing else asked, the waiting click is carried out when the answer comes; with Ctrl
    still held, the pointer's tick is held on every frame of the wait;
  - Page Up while a level move's click waits cancels the click (the climb stands, nothing moves, one metre charged);
    Page Down and Page Up cancel it all the same, and so does a Page Up that is refused for lack of movement. The keys
    go through their own handler (`FlightApi.KeyCommand`: the command and the message, no key delivery) and the message
    on the display is read: after the Page Up that was carried out it still shows the height and the movement spent,
    after the refused one the refusal, each with the one line "Pending flight order cancelled." added and nothing
    saying the height changed;
  - after a confirmed click with Ctrl still down, a second click at another point (for a height change made at once,
    and during a travelling order): the pointer's tick is held on the click and on every frame until Ctrl comes up, no
    aim and no order start, the first order is carried out; with Ctrl up the tick runs again within one frame (on the second
    and third frames after it, sampled one by one; on the first, the pointer's tick can still read the test's injected
    input of the frame before, so the run cannot say whether it is free there), and a new press of Ctrl aims again. Only the click's own press is kept: a Ctrl pressed
    anew over the interface while the route is checked is not, when the order is then confirmed, and when the order is
    instead refused (the flyer 9 cm farther, a dearer order) no aim or preview is left under that press, the pointer
    is not held, and a further click approves nothing (fourth owner review). Not run: ability targeting begun with the kept press
    still down (the press is then given up; source and review only); Page Up and Page Down during the walk of a move-then-climb order
    leave the order's climb unmade, its marker removed at the first key;
  - a flyer 9 cm farther from the destination is shown the route and cost from where it stands; with exactly the
    displayed total, 9 cm farther while the click waits refuses the order before anything moves; with movement to
    spare the order is refused as dearer than shown and a second click on the new cost carries it out, settled against
    the route as walked; 9 cm nearer is still the approved order;
  - with another search started on the flyer's own movement agent in the very call in which Flight asks for its
    route (a postfix on the product's request; the game's pathfinder serves one search per agent and cancels the
    earlier one or hands it back unsmoothed and unanswered, as happens when the game's click prediction asks the same
    agent): four previews show the route an undisturbed aim shows and two clicks are carried out. Before the fix every
    one of them was refused "no route to that point" (run 20261211T073252Z). Not proven by a run: an agent that
    takes no search at all because it waits for a path of its own (a stand-in for that did not hold in the game, run
    20261211T075438Z); its handling is covered by `ASearchThatAnotherSearchOnTheAgentTookThePlaceOf…` only;
  - with the game's screen-edge scrolling switched on for the stage and the camera's own reading of the pointer at the
    edge (`CameraRig.GetCameraScrollShiftByMouse`) replaced by the test ("pushed against the top edge" while it says
    so): the camera scrolls before and after an aim, and while an aim is shaped with the pointer pushed against the top
    edge the target rises, the pinned point does not move and the camera does not move
    (`FlightApi.AimEdgeScrollsHeld` counts the readings set aside);
  - at three or more screen sizes, idle and aiming, the hints are lines of the readout in the upper left, wholly on
    screen, with no visible element of the game's interface under them (the interface's own raycast on a grid of the
    readout's box), and the starting screen size is restored. A still of each is kept for the eye.
  No physical mouse button, Ctrl or Shift key is pressed and no physical pointer is at the screen's edge (elsewhere
  the harness keeps the game's screen-edge scrolling off, because the desktop's pointer is not the test's): a real
  pointer at the edge, a real Shift click and a real Ctrl are on the physical sheet. Offline: `AimPlanTests`
  (`AHeightKeyWhileTheClickWaits…`, `TheClickApprovesOneSequenceAndItsCostAsAMaximum`,
  `AFlyerThatDriftedNineCentimetres…`, `AHeightCommandDuringTheWalk…`).
- **`s06-panel-hidden` (Sprint 06, PR D; run as `s06-panel-hidden-open`):** ordinary mouse-and-keyboard play has no
  flight panel. With the diagnostic option at its default (off), the flyer is taken off by its Wings icon, aimed and
  moved by the injected gesture, refused once, and landed by the icon. At each stage (grounded, hovering, aiming,
  moving, landed; a still each) the panel is not shown, none of its objects exists (`FlightApi.PanelBuilt`), and the
  game's own UI raycast at the middle of where the panel was drawn hits nothing of Flight's. The cost and refusal
  feedback is read from the icon's hint, the aerial label and Flight's message. Then the option is switched on and off
  with a plan pending: the panel appears with working buttons and disappears with the plan dropped, and the flight's
  serial, height and recorded events do not change. Switching the option off hides the panel in that same call (its Confirm cannot be pressed before any frame passes). The option's window and save callbacks must be registered with the mod manager, and saving through that callback must write the value to the mod's settings file in the isolated copy. The Wings hint and the aerial label are required as drawn frames, and a sample without the game's event system does not count as a clear pointer. `s04-ui-panel` now switches the option on for itself (it is the
  diagnostic panel's scenario) and requires that it was off by default; `s04-gamepad` proves the controller's side (owner review of
  PR D): (1) in the game's gamepad mode with flight mode closed there is no panel (none built in that session yet) and
  the readout shows the one line that names the flyer and the open gesture; (2) holding D-pad right opens the mode and
  the full, actionable panel appears in place of the line; (3) closing it removes the panel and brings the line back;
  (4) closing it while D-pad right is still held removes the panel while Flight's layer keeps the release; (5) with a
  height planned, each of these closes the mode and leaves no panel and no plan: the game leaving ordinary play for a
  full-screen window (the inventory's own event opens nothing in the game's gamepad mode, so the full-screen game mode
  is started directly, recorded as such), a window that takes the controller without leaving ordinary play (an input
  layer pushed above Flight's, the harness's own: no particular game window is opened), and a change of the flyer (two
  selected characters with Wings on the ground, the other one taking off); so do the Wings ending, the disable and the
  refused unload during a hold. A test component compares the panel with the mode at the end of every frame of the run:
  no frame may show the panel with the mode closed, the mode open without the panel, or a plan without the panel.
- **`s06-key-cost` (Sprint 06, owner review of PR D; run as `s06-key-cost-open`):** what a flight key says an order cost
  in turn-based combat is the order's own receipt. On the flyer's own turn, grounded with its Wings and alone selected:
  the takeoff key (0.5 m), the height key (1 m) and the landing key from 1.5 m into Grease spawned under the flyer. Each
  message must end with exactly the cost and the movement left computed from the speed and the movement read before the
  key, and the turn must have been charged that. For the landing the harness halves the flyer's base speed in the
  instant the product's command entry returns, before the message is written (a postfix on `FlightApi.Execute`, test
  instrumentation, recorded with the speeds): Grease's own fall arrives a moment later and only on a failed save, too
  late and too uncertain to prove anything. A message computed from the unit after the command would report half the
  cost, and the scenario records that such a message would differ. Keys are window messages while the game holds the
  foreground; otherwise the keys' own handler is called without key delivery (`FlightApi.KeyCommand`: the same command
  and message), the tier recorded per key. Offline: `PanelViewTests.AnOrdersReceiptKeepsTheSpeedAndMovementItWasDecidedOn`
  (on `FlightPanelText.KeyMessage`, the text the key path itself shows), and the two landing outcomes that are not a
  plain landing: charged and then taken over by another effect (`FlightPlanTests.ALandingFinishedByAQueuedPassIsReportedByHowThatPassEnded`),
  and still finishing (`CombatMovementTests.ALandingWriteThatThrowsBeforeStoringIsChargedOnceWhenALaterTickSucceeds`).
- **Checks:** every native check is decided by `tools/RuntimeHarness/ScenarioChecks.cs` on measured preconditions and
  outcomes (an accepted transition measured at its height, ground found under every sampled frame, an idle hold, each
  labelled sweep point, the unit's own release event); a missing measurement fails.
- **Fixture:** a fresh copy of a mod-free development save; the master is never given to the game. On DATA the master is
  made by the supervised fixture tool `Invoke-NativeScenario.ps1 -Scenario s00-make-fixture` in the same isolated,
  reserved and restored copy: a new vanilla campaign started as the game's own `MainMenu.FastStartNewGame` does with a
  melee-armed pregenerated character, ordinary play reached (cutscenes awaited, dialogue ended without a choice), a second
  melee-armed pregenerated character recruited through the game's own `EntityCreator.RecruitNPC`, and one manual save
  written into the run profile; the save is copied into `<lab>\fixtures` by hand. It is the only fixture creation tool. It writes
  only into its own run profile. (The DESKTOP Sprint 1 runs used an owner-created SpiderCave save that is not on DATA.) A lab
  whose default master is another save (DESKTOP keeps that SpiderCave save under the default name) makes its fixture with
  the same tool, keeps it under another file name and selects it with `-Fixture <file name>`: a file name in
  `<lab>\fixtures`, never a path. The master must physically be a file of that folder: the folder inside the lab with no
  link or junction on its path, the master not a link and not hard-linked to a file elsewhere; anything else is refused
  before it is hashed or copied. Every run summary records the fixture's name and SHA-256.
- **Evidence:** `<lab>\evidence\native\<runId>\` (local; not committed): run summary bound to commit, DLL hash/MVID and
  harness hash; timeline; per-check results with engine observations; per-stage writer trace; screenshots; transition
  videos; loader and player logs; owner inventories. Sanitized results and reduced stills are committed under
  `docs/evidence/`.

Keyboard input in current runs is **window-message input**, not operating-system input and not a product API call:
each press posts `WM_KEYDOWN` and `WM_KEYUP` to the game's own `UnityWndClass` window, after confirming that window
belongs to the game process, so nothing can reach another application; the recipient window and process are recorded
and receipt is judged by the game's reaction (its native pause binding toggled and toggled back). It is attempted only
once the game holds the foreground, so a pass is foreground evidence; delivery without focus is not claimed. Statuses:
`not_run` when zero events were dispatched (no foreground, or no game window to address), `pass` when both presses
reached the game window and the pause state toggled and returned, `fail` for anything sent but partial, misdirected,
unobserved or unrestored (which fails the verdict). Pause and loader activation are restored to their captured values
afterwards. A historical failed input experiment stays failed; an API-only run never turns it into a pass. PR A's
elevation and restoration criteria rest on the native API scenarios, not on keyboard input.

A check that did not run is reported as not run. Source inspection and offline tests never substitute for a native
acceptance criterion.

## Sprint 11 · candidate 2

Use `Invoke-NativeGate.ps1` with the DESKTOP fast-start fixture as in [the practice sheet](evidence/s11/PLAYTEST.md). Repeat unattended trials with `-WithMods CallOfTheWild`. Retain every verdict and check the actual restoration record. The practice session is a setup and cleanup test only.

- `r01-throne-survey` requires the complete support, placement and overhead grids plus a real obstruction at the centre. `r01-galleries` requires both palace grids, the closed door, a western atrium hover and rejection of the withdrawn high target. Both it and `r01-arch-audit` keep collection and admission separate.
- `r01-throne-crossing` uses the same continuous input sequence as `r01-crossing` and `r01-watchtower`. Inspect both height checks independently of arrival. Each high click must visibly refuse, with no order or roll. Ground setup precedes the first takeoff. There is no reset between legs.
- `r01-walk-replay` uses a fresh, never-flown actor and the measured release points. A `control` check proves that the requested observation occurred. Its separate `pair` check requires the 5 cm endpoint and vertical standards. Keep failures even where ordinary ground movement also misses.
- [Candidate inventory and results](evidence/s11/FINAL.md) identify the exact shipping DLL and the different harness builds. The support observations concern these locations and the tested body only.

## Sprint 12 save trials

Only the existing native gate with the verified DESKTOP fast-start master can qualify these trials. Use a clean committed build that passed the Windows gate. Leave the prior save, evidence and any interrupted transaction intact. Check the journal and shared reservation before each operation. Only recovery may complete an interrupted transaction. Never repeat an indeterminate write.

| Scenario | Initial archive | Requested operations in one fresh profile |
|---|---|---|
| `s12-indoor-write` | fast-start copy | Save at 2.5 m on the throne-room strip |
| `s12-indoor-read` | indoor writer | Load, verify accepted descent and settled height, measure the chandelier crossing, land and walk |
| `s12-absent-write` | same indoor writer | Load without Flight, walk and save a different slot |
| `s12-return-read` | absent writer | Load with Flight and walk grounded |
| `s12-ground-write` and `s12-ground-read` | seed then ground writer | Grounded control |
| `s12-open-write` and `s12-open-read` | seed then open writer | Outdoor hover and resumed control |
| `s12-party-write` and `s12-party-read` | seed then party writer | Two separate source instances and a grounded party member |
| `s12-quick-write` and `s12-quick-read` | seed then quick writer | Moving manual request must be refused before a slot can be prepared. Then use the native quicksave command from rest |
| `s12-exit-write` and `s12-exit-read` | seed then exit writer | Native before-exit autosave from a real area transition. Reload at the point of departure |
| `s12-slots` | indoor writer | A, grounded B, A, airborne overwrite of B, grounded overwrite of B and A again. Only B is a write target. Two additional transitions test refusals while moving and while disabled with a blocked placement |
| `s12-late-write` | fast-start copy | A hook directly after Flight's header capture takes off a grounded companion through the public API while the flyer hovers. Both land, then the same hook takes off the only flyer from an empty roster. Each write must fail with no new slot and the takeoff must stand. The loader's unload callback, called in that hook after the takeoff, must be refused with Flight still active. Then an immediate independent takeoff and a two-flyer save must succeed, and after landing the same callback must unload Flight. Each refused write was a new slot, so the input fixture is what survives. Failed replacement of an existing slot is proved offline |
| `s12-practice` | indoor writer | Five-minute read-only practice. No save request or slot preparation is permitted |

Use `-Scenario` and `-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` on every call to `scripts/runtime/Invoke-NativeGate.ps1`. Use `-WithMods CallOfTheWild` throughout a modded chain. Consumers also require `-WriterRunId` with the exact successful producer identity. A path, an ordinary scenario, a different role, an older commit, a changed stack, altered evidence or an unverified writer archive cannot supply input.

The launcher validates the writer's final released verdict, replays its checks and verifies the actual recorded file. Every launch uses a new profile. Reader profiles have the verified seed outside Saved Games. Only the private, byte-identical transfer copy appears there. The harness witnesses the actual save it passes to the normal load flow. Kingmaker itself increments LoadedTimes on that copy. The harness decompresses the members, validates their sizes and CRCs, and requires every uncompressed byte except that precise counter increment to agree. Neither the master nor the producer archive is opened for write.

The ordinary product and harness must match the build receipt. The single removal scenario stages the harness with its dedicated manifest, verifies physical absence of Flight, checks loaded assemblies and requires the exact remaining roster. Both processes keep the requested third-party assembly and settings when selected. The run-owned profile, Steam blocks, owner inventory, neutral reservation, journal, lock, clean restoration and release requirements apply throughout. Every trial enforces its slot type, count and names. A matching archive alone earns no cold-load credit.

For every writer except the slot stress test and the late-flight probe, require one matched request, one slot preparation, one new archive and the loaded input. The late-flight probe requires three requests and preparations. The first two leave only the loaded input. The third creates the single new archive. The slot test creates B once and replaces B twice. At the second B state it observes two native automatic requests. Neither is armed for a write. An independent guard rejects unarmed slot preparation. Each prior file must retain its hash until it is reloaded, and each load may only increment the normal counter. The product must refuse, the transition must complete and B must resume controlled flight before the next probe or replacement. Its last archive is never a transfer source. Readers leave only their input. The normal game may update its load count. Before cold transfer, recheck the writer's request, result, summary, successful release, physical paths, stack and input/output digests. Keep raw archives and detailed evidence private.

The guard tests include a mismatched producer, bad roster, unsupported slot name, substituted bytes, truncated archive, extra counter change and drift exceeding 5 cm in aggregate. The existing combat interruption scenario checks the game's save prohibition without issuing a request. See [lifecycle](SAVE-LIFECYCLE.md), [candidate 2 evidence](evidence/s12/CANDIDATE-2.md) and [practice](evidence/s12/PLAYTEST.md).

## Sprint 13 · Fly spell, stage A

Rules and the missing-mod result: [FLY-SPELL.md](FLY-SPELL.md). Results: [evidence/s13/STAGE-A.md](evidence/s13/STAGE-A.md).

**How to run them.** Every Sprint 13 scenario goes through `scripts/runtime/Invoke-NativeGate.ps1`, once on Flight alone and once with `-WithMods CallOfTheWild`. The launcher refuses anything other than:
- the verified fast-start fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`;
- Flight alone, or the pinned Call of the Wild 1.14.4c-2.1 build and settings (`Assert-SpellRun`).

**Sprint 14 setup.** [The qualification record](evidence/s14/CLOSEOUT.md) separates the historical lab build from the player build. Only the library inventory (suppress) and survey (request) use special pre-load spell switches. Casts, controls, learned writers and Flight-present airborne trials start from defaults and use the saved player setting through the mod manager's method. Reinstall, upgrade and provider-addition readers test recovery before opting in. The unrequested control keeps the option off. Flight-absent runs stage no product.

**Input.** Learning, preparing and casting use the game's own level-up controller, spellbook, rest and cast command (`UnitUseAbility`). These are injected game operations, not physical input. The one direct buff injection is a labelled negative control.

| Scenario | What it must show |
|---|---|
| `s13-spell-inventory` | With explicit suppression, Flight's Fly is off and its GUIDs unheld. The product's 14 declared Wings identities all resolved and recognized, and an ordinary buff rejected. The whole library read, with anything unreadable listed. Every ability whose effect applies a flight-granting buff (AddFlying in any assembly, a Wings identity or the Airborne feature), with its lists, levels and the buff's component assemblies. Flight alone has none listed; Call of the Wild has only its `FlyAbility` at Sorcerer/Wizard 3. Also: the spellbooks on that list; the debug jumps present, unlisted and excluded; the product's existing-Fly verdict (Absent, or Verified with its timing and duration rank recorded); no spell hook and none of Flight's spell text, then none after the loader's unload |
| `s13-spell-survey` | After the lab request:<br>• the stack's registration: Flight alone, Flight's Fly on the Sorcerer/Wizard list and the seven other eligible class and specialist lists at level 3, one entry each; with Call of the Wild, that mod's Fly verified and Flight's registered but unlisted;<br>• one object per Flight GUID;<br>• Flight's Fly graph and text;<br>• the only Fly at level 3 on the list;<br>• the 14 Wings sources still recognized;<br>• the localization hook installed, and no spell hook after the loader's unload |
| `s13-spell-cast` | Two recruits of the sorcerer pregen, out of combat and grounded.<br>• A Wizard (base Intelligence set to 16, labelled test setup) learns Fly at Wizard 5 from the level-up's own 3rd-level offer, sizes its slots as opening the spellbook does, prepares and rests.<br>• A cast cancelled before it acts spends nothing.<br>• The real cast on the main character spends its one prepared slot and applies the recognized effect (caster, CL 5, at most 300 s). It grants permission and the target stays on the ground.<br>• A Sorcerer learns Fly at Sorcerer 6 and casts on itself: one 3rd-level use, CL 6, at most 360 s.<br>• A real Dispel Magic removes the exact instance, with failed rolls recorded.<br>• The buff added without a cast is not recognized |
| `s13-learn-write` | From the fast-start fixture, which no trial ever writes, so it stays the pre-learning recovery save:<br>• two casters learn Fly through level-up;<br>• the Wizard prepares it twice;<br>• the bars hold it, placed by the game when the bar initializes;<br>• the Wizard casts on the main character and the Sorcerer on itself.<br>One new manual slot `FLIGHT_S13`, with no Flight member. Every party member is recorded by identity, and the gate checks this baseline (on the writer and on every successful reader): one Wizard and one Sorcerer with the stack's Fly bound and usable on their bars, the Wizard's shortcut holding its available prepared copy with the engine offering one use, the Wizard's two prepared slots (one spent), and the two active, unsuppressed effects from the expected casters |
| `s13-learn-read` | Flight present. Cold load of that archive. Every member is as saved: spells known and prepared by GUID, uses, every shortcut with its bound spell, ability, toggle or item, whether that binding is the character's own and usable, the prepared slot it holds and the engine's own uses and availability, the Fly effects with their activity and suppression, and the unrelated state. No GUID is unresolved. Every warning, error and exception from before the archive is opened is recorded with its type, and none bears on the load (`SpellStateCheck.LoadProblem`: blueprint, GUID, serialization or load-failure lines; a warning counts as an error does). The main character walks |
| `s13-learn-absent` | Flight removed. Flight alone: the load must fail as the game's `LoadGameException` with no control and nothing written. The input must be unchanged (byte-identical, or changed by the load counter only), and exactly Flight's two GUIDs, referenced by the archive, unresolved (`SpellStateCheck.RefusalProblem`). Call of the Wild: the load must complete as saved, with nothing unresolved, and the main character walks |
| `s13-learn-absent-write` | Call of the Wild only: as the previous row, then one new slot `FLIGHT_S13_RETURN` |
| `s13-learn-return` | Call of the Wild only: Flight returned; the absent writer's save loads as saved |

**Verdicts.** `Get-SpellProblems` reads each scenario's measurements, not only its check labels:
- the stack and the owner of the spell;
- the inventory's Wings identities, flight-granting graph and existing-Fly facts;
- the preparation, the cancellation, the slot and use spending;
- the caster and the recipient (the main character) of each effect, its caster level and its time left;
- the exact dispel;
- the registration and its lists;
- the hooks after the unload;
- the writer's baseline;
- each trial's outcome, affirmative comparison, GUID scan, load diagnostics, walk and refusal proof (hashes, diagnostics, the exact unresolved set, the archive's references, no writes).

An absent field fails; a present empty one is read as a value. The fast-start fixture's bytes are pinned for every Sprint 13 scenario. Negative self-tests for each omission and contradiction run in the gate, one through the full run verdict.

**Trial rules.** The `s13-learn-*` trials follow the Sprint 12 transfer rules above:
- fresh profiles;
- a verified writer of the same commit, build and roster, with only the named transitions below for a provider addition or an upgrade,
- the fixed slot names and counts;
- one write per writer;
- readers leave only their input;
- a refused load may not write.

Sprint 14 adds three narrow readers. Each starts in a fresh disposable profile and leaves only its input.

| Reader | Accepted producer and evidence |
|---|---|
| `s13-learn-added` | Same build, standalone learned writer to the pinned Call of the Wild roster. Compare every legacy binding and the exact provider grants. The shared list contains only provider Fly. Check both original casts, both same-book refusals, the same-slot replacements, disabled eligibility and the Wizard's independent Sorcerer book. |
| `s13-learn-upgrade` | Only the pinned Sprint 13 writer for that stack. Verify its receipt, commit, hashes and slot before reading the older save with the Sprint 14 build. |
| `s13-learn-absent-reload` | Only the same-build Call of the Wild absent writer. Cold-load and walk with Flight still absent before the separate return reader. |

Two fixed F4 save pairs extend the same transfer checks. Both writers require the same-build standalone `s13-learn-write` receipt and the pinned provider in the new process. Each is limited to one new manual archive and checks the original cast, filtered choices, controller refusal and legal alternate in the same slot first.

| Spell flight during selection | Writer | Permitted slot name | Cold reader |
|---|---|---|---|
| Off | `s13-learn-pair-off-write` | `FLIGHT_S13_PAIR_OFF` | `s13-learn-pair-off-read` |
| On | `s13-learn-pair-on-write` | `FLIGHT_S13_PAIR_ON` | `s13-learn-pair-on-read` |

The readers require a matching writer, the same build and provider stack, and a fresh process. Compare each loaded book and bar with the post-choice snapshot. Require the original and replacement spells, with no provider duplicate. The [selection evidence](evidence/s14/F4.md) distinguishes the desktop adapter, gamepad collection and instant controller calls from rendered interaction.

The ordinary and practice readers keep the exact commit and hash checks. The [read-only rehearsal](evidence/s14/PRACTICE.md) uses a dedicated airborne writer. A descent retry cannot supply it.

The Flight-absent pair stages the harness with its dedicated manifest, as `s12-absent-write` does.

## Sprint 13 · Fly spell, stage B

Rules: [FLY-SPELL.md](FLY-SPELL.md) (Flying on the spell). Results: [STAGE-B.md](evidence/s13/STAGE-B.md).

**Setup.** Use the player option with Flight alone or the pinned provider except in the unrequested control. A Wizard recruit learns, prepares and casts Fly on the main character through the game's own operations. The main character's armor and off-hand shield are removed first, so 60 ft is the unencumbered case; medium armor and a medium load are put back where a row needs 40 ft (test setup). Turn-based rows enter the game's own turn-based combat against one inactive enemy and act on the flyer's turn.

**Input.** The recipient's Fly command is clicked through its bar slot (`OnClick`). The height keys and orders go through the player's command path (`Outcome`), and aimed orders through the injected aiming input as in Sprint 8. None of this is physical input.

| Scenario | What it must show |
|---|---|
| `s13-spell-cast` | Stage A's cast, with one change: the effect is now the recipient's flight source (the stack's Fly buff), and the cast alone lifts no one |
| `s13-fly-play-open` | Out of combat:<br>• the recipient's bar shows the Fly command with its next order and time left; the caster's bar does not;<br>• a store of it keeps an empty slot and it still shows;<br>• with no Wings, the player's ascend takes off on the spell and climbs, the command is lit, and it lands with the spell going on;<br>• with Wings and Fly both on, the generic ascend takes the Wings, the Fly command refuses that flight, and after landing the command takes off on the spell;<br>• a second character's own Fly takes off on its own command at the same time, both at 60 ft;<br>• the airborne Sorcerer casts Fly on the Wizard (one use spent) and stays up;<br>• both land on their commands and move at the ground speed each had just before its takeoff |
| `s13-fly-budget-open`, `s13-fly-budget-pilot-open` | Pilot off, then on (forced dice, the roll shown):<br>• the command takes off at 0.5 m; airborne the speed is 60 ft (6.096 m/s);<br>• on the flyer's turn, 1 m up costs 2 m and 1 m down 0.5 m (pilot on: the vertical climb's Fly check and its modifier shown);<br>• with a medium load 40 ft, light again 60 ft;<br>• a 3 m move with a 1 m climb approved with exactly its displayed total, charged that total within 15 cm, at 60 and 40 ft (medium armor);<br>• 10 cm short of that total, refused before the click with nothing spent;<br>• a fresh 3 s budget (18.288 m at 60 ft, 12.192 m at 40 ft): a level 10 m order travels and leaves the rest;<br>• the command lands for half the drop, the spell going on (same instance), and takes off again with no slot spent |

| `s13-fly-unrequested-open` | Call of the Wild only, with no lab request: that mod's Fly verified and recognized when cast, Flight's own spell registered but unlisted, spell flight not admitted; no command, no source, the ascend and the direct takeoff refused; the Wings still fly |
| `s14-fly-ordinary-open` | Both stacks, with no lab request of any kind (Sprint 14): the defaults (the option off; Flight's own Fly registered for saves and not offered: `RegisteredNotOffered` alone, `RegisteredUnlisted` beside the verified Fly; spell flight not admitted); the experimental **Spell flight** option switched through the mod manager's own settings call (injected, recorded as such, not a physical click); then exactly one Fly on the Sorcerer/Wizard list at level 3 (Flight's alone; that mod's with Call of the Wild) and on the Wizard's and Sorcerer's spellbooks; a Wizard recruit's level-up offers and selects it from that list, prepares it and casts it on the wingless main character, who stays on the floor; the recipient's Fly command shows its time left, takes off at 0.5 m on the spell, lands and takes off again; the option refused in the air and restored on landing. Both settings writes are read back. Check actual item exclusion and each eligible list against the independent inventory. The casting trial covers Sorcerer resources. Physical input remains open |

**Rounds 2 and 3 (Codex R1-F1..F11, R2-F1..F4).** `s13-fly-play-open` also observes the command through the game's UI (drawn UI: injected UGUI pointer events on the drawn slot or button):
- the slot the bar draws, the spell's own sprite, its light and drawn hover text;
- UGUI press and release, every click the recipient's own;
- holds across an order, selection or effect change;
- the diagnostic panel's Confirm held on a grounded plan across a same-price recast and the panel's redraw, then a fresh press;
- the drag refused, the unrelated shortcuts kept;
- the Wings icon beside the spell.

A one-free and a full bar are measured through the product's placement and the command's own click (not the drawn bar: the game draws only the bar's visible page).

The budget scenarios also measure (command path, with the game's own turn budget read):
- from a turn begun on the ground: the takeoff at the spell's speed (exact, short, overload, explicit and generic, 1.5 m), the 0.5 m takeoff without a roll, and under the pilot the 1.5 m takeoff's DC 20 climb check, a forced failure and its refused retry; the threshold and the slow-flight check drawn in the readout (pilot);
- a hold across a turn;
- a stale approval: the game's Slowed condition (test setup) applied on the click's own frame; a fresh order with it still on, charged at the restricted speed; the next turn's threshold under it (pilot); a takeoff under it;
- under the pilot, a climb key's confirmation across that speed change;
- the whole move at 60 and 40 ft (the budget less 1 mm), with the acting turn's last readings, and a stopped order;
- under the pilot, a priced right-angle corner with its roll drawn in the readout;
- after the second takeoff, the effect and the caster's uses read again.

`s07-travel-open` adds a Wings landing and retakeoff after a 30 to 40 ft change in the same turn: the turn's threshold, forecast and distance flown are kept. The pilot budget adds a turn with both sources: the Fly command lands, the Wings take off to 1.5 m (their price, no check), and 7 m on them is judged at the turn's own threshold.

**Verdicts.** `Get-FlyPlayProblems`, `Get-FlyBudgetProblems` and `Get-FlyUnrequestedProblems` read each scenario's own record for its stack, including the actor, the engine's speeds, the budgets available before each order, arrival, the drawn rolls and the fresh readings. Round 4 adds the recipient's own drawn slot and active mark, the Wings toolbar's drawn marks and the cast's own effect through the second takeoff. Round 5 adds the cast and the cycle's effects live and the cycle's clicks bound to the recipient. Their positive fixtures are Stage B's round-5 native records (`tests/runtime/fixtures/s13b`), and their negatives go through `Get-RunVerdict`.

**Regressions on the same build:** `s12-late-write`, `s03-hover-unload`, `s07-budget-open`, `s08-aim-steady-open`, `s07-travel-open`, on both stacks.

**Gate fixtures.** Stage B's cast records replace stage A's two cast fixtures (`tests/runtime/fixtures/s13`), sanitized by the same rule.

## Sprint 13 · Fly spell, stage C

Rules: [FLY-SPELL.md](FLY-SPELL.md) (When the spell ends in flight). Results: [STAGE-C.md](evidence/s13/STAGE-C.md).

**Setup.** As stage B. The spell's end is made by the game's own rules (test setup where named): its expiry by shortening the live effect's end time (test setup) and letting the game end it; in real time a dispel is the Wizard's own Dispel Magic cast twice with forced dice (test setup: a 1, then a 20), each dispel rule on the bound effect observed through its resolution (the failure leaves the flight as it was, the success starts the descent); on the flyer's turn, the game's Dispel Magic rule against that effect with no check (test setup); a recast is the game's cast rule. Descents are sampled every frame: height, position, the game time each frame applied, and the game clock.

| Scenario | What it must show |
|---|---|
| `s13-fly-descent-open` | Out of combat, every descent sampled each frame from before the removal through the release:<br>• the expiry from 0.5 m, continuous to contact;<br>• a 1 s pause midway (the harness's own, undone and read back), with nothing moving;<br>• a second Wizard's Fly replacing the first's: a free release, then the command on the second caster's effect;<br>• controls during a descent: a move underway stopped, a new move, a height change and the ascend refused, a walk after landing;<br>• CantMove keeps the flight; Paralyzed releases it free with the same effect;<br>• another writer mid-descent, admitted only on the product's exact marked carrier of a live, running descent: let go, reported as released by another cause (the foreign writer);<br>• a Ctrl aim during a descent, with the Wings on and on the spell alone (the game paused): the preview and the confirmed click refused with the descent's reason, no order dispatched, no leg, move, roll or charge;<br>• the expiry from the envelope's top (9 m): orders refused and the command naming the descent, straight down at 3.048 m/s of game time (9 m / 3.048 = 2.95 s, within two frames), landed, then a walk;<br>• failed dispels leave the flight up; the successful one descends from 6 m the same way;<br>• a recast while airborne replaces the effect: the old flight is released free, with no descent, and the command takes off on the new effect;<br>• with Wings also on, the spell's expiry descends on the spell; the Wings stay on and take off afterwards;<br>• during an unpaused descent (round 6), a press and its release on the Wings slot and on the Fly command's slot, at least one measured descent step (5 cm) apart, give the descent's reason with the toggle unchanged and nothing dispatched or spent; a press held across the descent's end is refused as changed (injected UI pointer events, no physical input) |
| `s13-fly-descent-turn-open` | In turn-based combat:<br>• a paid order on the flyer's turn ended by a dispel: no further leg, charged within its quote, orders refused, the game clock still; the descent runs on that turn's frames and lands;<br>• after a recast by the game's cast rule and a climb to 3 m, the effect runs out between turns and the flyer descends as the time passes;<br>• the flyer's next turn: on the ground, no Fly command, the takeoff refused, the turn ends normally |

**Verdicts.** `Get-FlyDescentProblems` and `Get-FlyDescentTurnProblems` read each scenario's own record for its stack: the frame samples themselves (each sample's game delta and pause state drive the drop to the next sample: every drop 3.048 m/s times the preceding delta within 2 mm, the final partial step within the last owned sample's own drop, the time to contact against height / 3.048, monotonic, drift, the last owned height before the release, the carrier 0 and the character within 5 cm above its support at the release), the recipient, the cause and the landing in the product's report, the bound flight and effect, the forced dice and the resolved dispel rules on the bound effect, the second caster, every cell's own cast (this stack's spell by the recorded Wizard) and recipient, the recast's old and new identities, the aim's click and refusal, the paid order's approved terms and click, the receipt's components against the movement and climb observed, the interruption's admission and the harness's pause undo, and the cells above. Their positive fixtures are Stage C's native records (`tests/runtime/fixtures/s13c`), and their negatives go through `Get-RunVerdict`.

**Flight identity over the owned interval (rounds 6 and 7).** Every descent trace, real-time and turn-based, is measured from its own samples: the owned samples before the removal carry one flight serial (0 or more), every owned sample after the removal carries the same serial, the no-flight sentinel -1 appears on unowned samples only, and at least one owned sample follows the removal. In turn-based combat the paid order's source token equals the dispel trace's token, and the later flight (the recast's expiry) has a different serial, a different token and a different effect instance. Each source token, real-time and turn-based, is complete (the stack's Fly blueprint, '#', a positive integer). On every owned sample the native carrier and the measured height above the support agree with the owned height within 1 cm (the native records agree within 0.0001 m and 0.0004 m), and the support is never missing. The real-time dispel trace reconciles with both attempts: the failed one holds the same flight and effect at its measured height without a descent, the successful one starts the traced descent there; the replacement and helpless release reports are the recipient's. A compulsory move underway when the spell ends goes on: only Flight's own order and the player's own move stop at the removal. That rule (`MagicalDescent.StopsMoveAtRemoval`, called at the removal in `FlyDescent`) is covered by its behavior test and its source only: no native compulsory move of an airborne flyer could be produced. Out of combat the game's fear controller issued no move for the frightened flyer (run 20261219T091819Z), and in turn-based combat the game's AI made no move for it on its own turn (run 20261219T093505Z). Both attempts stay in the scenarios as diagnostic records (not required); a record that ever carries a real compulsory move is held to the full checks. The flight serial and the source token's counter are separate identities kept by different parts of the product: they are compared each with its own kind, never with each other (in these runs they happen to agree). The toolbar cell is bound to its own cast (this stack's spell by the recorded Wizard, a well-formed instance that no other effect observation in the record holds, on either stack's Fly blueprint (source tokens are counters and are not compared with effect instances), the recipient's own takeoff) and to its own landing report (the recipient's expiry from the height its presses began at, landed, no other cell's report); the Wings gesture must be refused with the Wings text and the Fly command's answered busy with its own, each with exactly one handled click and its release measured.

**Also on the same build:** `s13-fly-play-open`, `s13-fly-budget-pilot-open`, `s09-destinations-loss-open` (the Wings' loss in motion keeps its guarded release), `s12-late-write`, `s03-hover-unload`, on both stacks.

## Sprint 13 · Fly spell, stage D

Rules: [FLY-SPELL.md](FLY-SPELL.md) (Saves of a spell flyer). Results: [STAGE-D.md](evidence/s13/STAGE-D.md).

**Setup.** The Sprint 12 transfer rules: a writer process makes one save and exits; its reader is a separate cold process on the exact archive, with matching builds. Throne room: a Wizard recruit casts Fly on the main character and stands aside (test setup); a Wings companion hovers at 1.5 m.

| Scenario | What it must show |
|---|---|
| `s13-air-write` | The main character on the Fly spell at 2.5 m by its own command, the Wings companion at 1.5 m; one settled save |
| `s13-air-read` | Cold load: the same effect (same end time, live), the command lit; to 0.5 m and under the chandelier; a climb; the spell's end and the controlled descent while the companion stays up; the companion lands; the command gone; a walk |
| `s13-air-retry-write` | A save refused during the descent before any slot is prepared; after landing, one save |
| `s13-air-absent-write`, `s13-air-return-read` | Call of the Wild: the airborne save loads with Flight removed (grounded, walk, save); restored, that mod's Fly is still running and its command takes off |
| `s12-indoor-write`, `s12-indoor-read` | The Sprint 12 Wings pair, unchanged |

**Round 3: the archive itself (Codex R1-F3).** Each air writer reads its new archive read-only (`party.json` and `player.json`, references resolved) and records, marked `archive-v1`: for both flyers the saved height carrier (`FlyHeight`) and both position vectors (`Position`, `PreviousPosition`), which must be on verified ground (carrier 0, the live point, the support's height, the previous position equal to the saved one); the saved Fly effect's caster, caster level, end time, active and suppressed state and the save's game time, which must match the live effect read just before the save; and the caster's Fly spellbook (known, slots, available), which must match live. Each cold reader records the same from its input archive and the live effect right after the load: the same caster and level, the same end time, and the time left following from the saved end and the clock. The retry's grounded save must hold no Fly effect.

**Round 4: verdicts (Codex R1-F3, R1-F4, R1-F5, R2-F1 of stage D).** On every air trial the archive rule (`stateRule: archive-v1`) is required: a missing or altered marker fails, and no record selects a weaker path by omitting it. The absent writer is read on both sides: its input archive (both flyers grounded where the record started them, one Fly effect from its caster who owns the spellbook, the live state just after the load agreeing) and its own save (the main character where its walk ended, the companion where it stood, the same effect and spellbook, the clocks running forward). An archived cast must be the recorded Wizard's. The recorded source token (`name#counter`, a positive counter) and the flight serial are separate identities, each compared only with its own kind: the resumed flight's token is kept through the height change and is the descent's bound token; the descent's serial at start is the snapshot's serial. Each descent trace (the reader's and the retry probe's), with samples `[frame, delta, clock, x, z, carrier, owned, aboveSupport, serial, removed, paused]`, must have consecutive frames, the flight's serial on every owned sample, the `-1` sentinel (owned and serial) on every unowned sample, the removal flag only on owned samples and the release sample, at least one owned sample after the removal, a carrier that never rises after it, never owned again after the release, and the harness's preceding-delta derivation (3.048 m/s, each step within 2 mm, the serial kept, carrier 0 at release). The Fly controls are bound to the setup cast: the source watch saw only the flyer's own bound instance (no foreign, substituted, unbound or lost flight, no other flyer's source); the level click is one committed move; the combined order and the first wheel are one order, settled once, with a reconciled receipt; each gamepad order is one complete command with its own arrival and settlement count, never rolled; the real-time cells keep the setup's spell instance; the wrong-icon verdict is stack-specific (this stack's cast and sources, each climb's own committed flight on a `name#counter` token, never superseded, ending in its own arrival).

**Integrated save and control evidence.** Each airborne record and controls setup must declare `dRound: 4`. Missing data fails replay. The save checks include the native archive, the same three party members at the transfer boundary, spent and available Mage Armor preparations, a single usable shortcut and the caster's spent Fly slot. A removal and return may change the Flight command. The role identities, unrelated shortcuts and spellbook entries must survive. The harness also checks the Wizard, companion and recipient against measured floor support at teardown, even after an earlier failed read.

**Resume identity.** The snapshot stays at version 1. Flight resolves the saved buff reference in the verified party graph, checking the recipient, descriptor, spell, parent cast, caster and effective level. Admission compares those identities to the live effect before any altitude write. Ambiguity, overload, suppression, expiry or a changed cast keeps that recipient grounded. Other flyers are evaluated independently.

**Charges and action state.** The turn test compares the unit's actual standard action, ability availability and cooldown at four points through an interrupted climb. A hover preview may say `WillBeUsed` while the action is still available. Record the prediction separately. Check the paid order's single receipt against movement spent and check again after landing. For controller Land, convert the unspent time at the stack's ground speed. The fixture runs at 3.048 m/s on Flight alone and 4.064 m/s with Call of the Wild after the landing.

**Controls on the spell.** The qualified Wings cells run on the Fly spell, at the spell's prices (FLY-SPELL.md, Height prices), on the open route. A Wizard recruit casts Fly on the wingless main character through the game's own cast; no Wings are granted. The source watch requires every takeoff to be bound to the flyer's own effect of the stack's Fly buff. Input tier: the product's input injection (mouse, keys, wheel) and injected Rewired buttons and axes. The moves are the game's own. The pilot's dice are fixed at 20 where a check is rolled. Physical input and controller delivery are not observed.

| Scenario | What it must show |
|---|---|
| `s13-fly-controls-open`, `s13-fly-controls-pilot-open` | The `s09-destinations` cells on the spell (pilot off; pilot on), with the experimental destination controls turned on by the harness and restored after:<br>• the grounded PageUp takeoff;<br>• the ordinary level click;<br>• the PageUp/PageDown preview over the flyer and the Page keys' fallback;<br>• the first Ctrl+wheel edit;<br>• level, vertical and combined orders in turn-based combat, with forecasts and debits: level 4 m costs 4, 1 m up costs 2, 6 m forward and 1 m up costs 8 (pilot on 7);<br>• a changed approval refused and recovered, and cancels;<br>• Shift, UI and non-movement input left unclaimed;<br>• delayed routes and the native handover.<br>Then the spell's price table, each order previewed and checked against the formula for the route shown:<br>• level 4 m costs 4;<br>• 4 m forward and 2 m up costs 8 (pilot on 6);<br>• 2 m straight up costs 4;<br>• 4 m straight down costs 2, carried out for exactly its quote;<br>• 4 m forward and 2 m down costs 5 (pilot on 4).<br>A cancelled preview spends and rolls nothing. |
| `s13-fly-pad-open` | In gamepad mode, the `s09-pad-floor` cells on the spell:<br>• entry and takeoff, the cursor, a forced close and a pending cancel;<br>• a roof refused (a harness collider 2.5 m up), approval and recovery;<br>• vertical, level and combined orders: 1 m up costs 2, a combined 1 m climb costs its path plus 2, a level order costs its path;<br>• Land from 2.5 m costs half the drop (1.25 m);<br>• exit. |
| `s13-fly-wrong-icon-open` | Pro's W1, out of combat, a recipient with both the Fly spell and Wings, the bar slots' own pointer-down, pointer-up and click handlers (injected UI events): five 8 m climbs from 0.5 to 4.5 m on a clear heading — on the spell uninterrupted; on the spell with the Wings action pressed halfway and held through arrival, then clicked; on the Wings uninterrupted; on the Wings with the Fly command pressed halfway; on the spell with the Fly command pressed halfway (the right icon). Each wrong press must reach the uninterrupted climb's height (within 0.15 m) with its own arrival message, no held-change refusal, the source's own refusal at the click and the character still up on its source; the right-icon press holds (within 0.1 m) and lands on its click. Each climb records any interruption of its order and who caused it. |
| `s13-fly-realtime-open` | **Retired in Sprint 16**: the gate no longer runs it (real-time combat keeps flyers airborne); `s16-realtime-spell-open` runs the new contract on the spell. Its expectations describe 0.1.5. The existing grounded fallback, on the spell:<br>• an aimed order under way when real-time combat starts is ended and the flyer landed, with the same spell instance still running;<br>• the Fly command takes no one off in real-time combat;<br>• after a switch to turn-based during the combat, the command takes off on the flyer's turn for 0.5 m of movement;<br>• switching back to real time lands it again. |

The real-time fallback also requires an ordinary ground walk of about 3 m in the same combat, measured to rest on support with AI control restored.

The separate `s13-fly-crossing` trial uses the throne room's central carpet. Face the destination bay, request the route at 5.5 m, then descend and request it again at 0.5 m. Repeat in reverse. The high preview must name the obstruction and refuse one click before any order, settlement, charge or roll. The low flight must put the actual footprint under the surveyed chandelier point and arrive within 5 cm. The injected roof test remains a separate control.

Physical mouse delivery, visible Ctrl flashing, controller delivery, first visible frame and pose remain owner observations.
