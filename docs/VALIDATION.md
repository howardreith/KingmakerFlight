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

`scripts/Test.ps1` (controller gate `test`) on the exact committed candidate: repository hygiene (no binaries, saves,
logs, personal or installed-game paths), Info.json/loader-pin consistency, hash-pinned loader compile references
(UnityModManager 0.31.1, Harmony12 1.2.0.1), the qualified game reference identity (`references/game-identity.json`),
product and harness build with warnings as errors, and the offline tests.

## Native scenarios

`scripts/runtime/Invoke-NativeScenario.ps1 -Scenario <name>` runs one scenario as an owned transaction:

- **Target:** only the disposable full game copy at `<lab>\game-copy\PathfinderKingmaker`, prepared by
  `scripts/runtime/Initialize-GameCopy.ps1`, launched directly (never through Steam, which would start the owner's
  installed game). The owner's installation is never written.
- **Profile isolation (two layers):** the copy's Unity company identity is `KMFlightTest` in both of Unity's identity
  sources (`globalgamemanagers`: persistent-data path and PlayerPrefs registry key; `app.info`: player log path), the
  launcher refuses a copy without both, and `-logFile` sends the player log into the run's evidence folder; inside the
  process the test-only
  harness redirects the game's persistent-data root, saves and area cache to a run-owned profile, blocks Steam
  remote-storage replication (whose local mirror is shared with the owner's install), and fails closed if Unity's
  persistent-data or log path resolves into the owner's profile. Runs never save. (Sprint 1 found the `app.info` log
  path the hard way: one early run overwrote the owner's player log before it was stopped; see the S01 results.)
- **Proof, every run:** the owner's profile tree, `HKCU\Software\Owlcat Games\Pathfinder Kingmaker`, the Steam
  remote-storage mirror for app 640820 and the live installation's Mods/loader/root files are inventoried before and
  after, and the owner's small profile files are byte-copied first; any difference fails restoration (files with a byte
  copy are put back and reported as a leak, which also fails the native gate), and the lock and journal stay for
  `-RecoverOnly`. The harness also asserts
  the resolved paths in-process.
- **Locks:** a run refuses to start while any sibling lab's runtime lock, an interrupted Flight run, or any Kingmaker
  process exists; it holds `<lab>\runtime-state\flight-runtime.lock` until restoration is confirmed.
- **Fixture:** a fresh copy of an owner-created, mod-free development save; the master is never given to the game.
- **Evidence:** `<lab>\evidence\native\<runId>\` (local; not committed): run summary bound to commit, DLL hash/MVID and
  harness hash; timeline; per-check results with engine observations; screenshots; transition videos; loader and
  player logs; owner inventories. Sanitized results are summarized in `docs/sprints/`.

Real OS input needs the game window to hold the Windows foreground. The harness asks for it using only the game's own
window and never sends input to another application; when Windows refuses (another application holds the foreground
on an unattended desktop), the run records real input as `not_run` with the reason, and the native gate prints that
status. A run whose input was sent but not observed by the game fails.

A check that did not run is reported as not run. Source inspection and offline tests never substitute for a native
acceptance criterion.
