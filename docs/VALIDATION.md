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
- **Profile isolation (two layers):** the copy's Unity company identity is `KMFlightTest`, so Unity's persistent-data
  path, PlayerPrefs registry key and player log resolve outside the owner's profile; inside the process the test-only
  harness redirects the game's persistent-data root, saves and area cache to a run-owned profile and blocks Steam
  remote-storage replication (whose local mirror is shared with the owner's install). Runs never save.
- **Proof, every run:** the owner's profile tree, `HKCU\Software\Owlcat Games\Pathfinder Kingmaker`, the Steam
  remote-storage mirror for app 640820 and the live installation's Mods/loader/root files are inventoried before and
  after; any difference fails restoration, and the lock and journal stay for `-RecoverOnly`. The harness also asserts
  the resolved paths in-process.
- **Locks:** a run refuses to start while any sibling lab's runtime lock, an interrupted Flight run, or any Kingmaker
  process exists; it holds `<lab>\runtime-state\flight-runtime.lock` until restoration is confirmed.
- **Fixture:** a fresh copy of an owner-created, mod-free development save; the master is never given to the game.
- **Evidence:** `<lab>\evidence\native\<runId>\` (local; not committed): run summary bound to commit, DLL hash/MVID and
  harness hash; timeline; per-check results with engine observations; screenshots; transition videos; loader and
  player logs; owner inventories. Sanitized results are summarized in `docs/sprints/`.

A check that did not run is reported as not run. Source inspection and offline tests never substitute for a native
acceptance criterion.
