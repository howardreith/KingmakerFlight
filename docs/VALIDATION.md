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
  check sibling labs' locks, game processes and interrupted runs, and it refuses before any mutation if one exists.
  Recovery refuses while a live launcher still holds the lock, adopts a stale lock otherwise, and acts on the journal's
  last completed phase (a run interrupted during its inventory changed nothing). The journal is written atomically.
- **Identity at launch:** the executable, game assembly, loader, Harmony12, app ID and identity files are measured from
  the copy at launch; the game assembly must be the qualified build; the staged product, its manifest and the harness
  must be byte-identical to the clean build receipt of the current commit.
- **Proof, every run:** the owner's profile tree, `HKCU\Software\Owlcat Games\Pathfinder Kingmaker`, the Steam
  remote-storage mirror for app 640820 and the live installation's Mods/loader/root files are inventoried before and
  after and compared exactly (same lines, same order). Small owner profile files are byte-copied first. Any difference
  is a leak: it is recorded with its first differing lines and an incident record, byte-copied files are put back, and
  the leak verdict is kept even when the repair succeeds; the journal stays unless the owner's state is restored.
- **Verdict:** a run passes only with the expected scenario outcome, a game that exited by itself with code 0, and a
  clean restoration. `s01a-teardown` deliberately aborts right after a confirmed takeoff and passes only when the
  harness teardown left the unit grounded and unowned.
- **Checks:** every native check is decided by `tools/RuntimeHarness/ScenarioChecks.cs` on measured preconditions and
  outcomes (an accepted transition measured at its height, ground found under every sampled frame, an idle hold, each
  labelled sweep point, the unit's own release event); a missing measurement fails.
- **Fixture:** a fresh copy of an owner-created, mod-free development save; the master is never given to the game.
- **Evidence:** `<lab>\evidence\native\<runId>\` (local; not committed): run summary bound to commit, DLL hash/MVID and
  harness hash; timeline; per-check results with engine observations; per-stage writer trace; screenshots; transition
  videos; loader and player logs; owner inventories. Sanitized results and reduced stills are committed under
  `docs/evidence/`.

Real OS input needs the game window to hold the Windows foreground. The harness asks for it using only the game's own
window and never sends input to another application; a key-down is sent only while the game holds the foreground and
its key-up always follows, even after focus moves or the run is cancelled. When Windows refuses the foreground (another
application holds it on an unattended desktop), the run records real input as `not_run` with the reason, and the native
gate prints that status. A run whose input was sent but not observed by the game fails.

A check that did not run is reported as not run. Source inspection and offline tests never substitute for a native
acceptance criterion.
