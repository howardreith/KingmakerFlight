# Validation policy

Kingmaker Flight distinguishes six kinds of evidence and never relabels one as another:

| Kind | What establishes it |
|---|---|
| Source inspection | Reading the decompiled installed game (kept locally, never committed). States what code would do. |
| Offline behavior | `scripts/Test.ps1`: product logic against fakes that model the native contract; asserts outcomes. |
| Loader binding | The product loads under Unity Mod Manager in the game copy and its entry points run. |
| Native API scenario | The runtime harness calls the product in the running game and observes engine state independently. |
| Real input | Operating-system input events reaching the game window (recorded per scenario). |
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
  (`tests/runtime`: lock contention, live-launcher recovery refusal, interrupted-inventory recovery, linked or
  hard-linked paths, misdirected profiles, exact registry/file inventory comparison, leak verdicts after repair, stale
  runtime identity, and verdicts for early errors and forced termination).

## Native scenarios

`scripts/runtime/Invoke-NativeScenario.ps1 -Scenario <name>` runs one scenario as an owned transaction; the controller
gate `native` (`scripts/runtime/Invoke-NativeGate.ps1 -Scenario <name>`) builds the candidate, runs it and prints a
compact review-evidence record (stage observations, writer trace, hold, reach sweep, stills, input, teardown, runtime
identity, restoration) into the gate log.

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
  the owner's profile. Runs never save. (Sprint 1 found the `app.info` log path the hard way: one early run overwrote the
  owner's player log before it was stopped; see `docs/evidence/S01-A-NATIVE.md`.)
- **Exclusive ownership:** every runtime operation (scenario, copy preparation, recovery) first takes
  `<lab>\runtime-state\flight-runtime.lock` and keeps it open and unshared for its whole duration; only then does it
  check contention and interrupted runs, refusing before any mutation. Contention is what the sibling Kingmaker labs on
  DESKTOP actually honor: each of their launchers refuses to start while a game process runs (Mounted Combat checks
  Kingmaker, Wrath and UnityModManager; Waking Rune and Buff Planner check Kingmaker) and checks its own lock file; no
  shared lock file exists that they would honor for Flight, and Flight does not modify sibling labs. Flight therefore
  checks every sibling lock file and those processes at entry, again immediately before launch, and every two seconds
  while its game runs, when only its own game process may exist, and again before restoration compares owner state;
  any contention ends the run and fails its verdict. **Open (owner decision):** a sibling that does not honor Flight's
  lock can still begin its own transaction while Flight prepares, stages or restores its copy before a Flight game
  process exists; no reservation honored by the sibling launchers exists within the authorized scope, so the
  cross-lab exclusion criterion stays blocked until the owner decides on a shared reservation.
- **Recovery and journal:** recovery refuses while a live launcher still holds the lock, adopts a stale lock otherwise,
  and acts on the journal's last completed phase (a run interrupted during its inventory changed nothing). Journal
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
  An app mirror that is absent and a Steam account that is absent are the same state. Any difference is a leak: the
  first incident record (written once, never replaced, consulted by every recovery) and the journal's leak entry are
  written before byte-copied files are put back, so the leak verdict survives the repair, any interruption and any
  journal generation; later comparisons are recorded separately; after a leak the journal stays (no new run
  starts until a supervised `-RecoverOnly`) and the native gate starts no further scenario. The copy's Mods folder is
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
  independently of optional reads, which are confined to the step that needs them. It then waits (bounded) for pending
  releases and measures the outcome; diagnostics before cleanup are best effort.
- **Verdict:** a run passes only with the expected scenario outcome, every check passed, a successful error-free
  teardown (carrier exactly 0, entity on its surface, view on the entity, no product record), a game that exited by
  itself with code 0, no contention, a clean restoration, and every mission-critical check of the scenario present by
  name and passed (an omitted check fails like a failed one); `s01a-elevation` also needs its before, raised, 6 m and
  restored stills non-empty and fails on an explicit real-input failure. `s01a-teardown` deliberately aborts right
  after a confirmed takeoff with the next diagnostic read and the next ownership-count read armed to fail, and passes
  only when both exact injected failures were observed, the product landing still ran and the teardown left the unit
  grounded and released. `s01a-deadline` passes only with the host's deadline stop, an airborne product record at
  expiry and a grounded teardown.
- **Checks:** every native check is decided by `tools/RuntimeHarness/ScenarioChecks.cs` on measured preconditions and
  outcomes (an accepted transition measured at its height, ground found under every sampled frame, an idle hold, each
  labelled sweep point, the unit's own release event); a missing measurement fails.
- **Fixture:** a fresh copy of an owner-created, mod-free development save; the master is never given to the game.
- **Evidence:** `<lab>\evidence\native\<runId>\` (local; not committed): run summary bound to commit, DLL hash/MVID and
  harness hash; timeline; per-check results with engine observations; per-stage writer trace; screenshots; transition
  videos; loader and player logs; owner inventories. Sanitized results and reduced stills are committed under
  `docs/evidence/`.

Real OS input is confined to the game: each press posts `WM_KEYDOWN` and `WM_KEYUP` to the game's own main window
handle, after confirming that handle belongs to the game process, so the events travel through the game's message
queue and cannot reach another application whatever holds the focus; the recipient window and process are recorded and
receipt is judged by the game's reaction (its native pause binding). When the game has no window to address, nothing is
sent and real input is `not_run`. A refused first press ends the sequence; a sequence that was sent but not observed as
both transitions is `fail` and fails the verdict.

A check that did not run is reported as not run. Source inspection and offline tests never substitute for a native
acceptance criterion.
