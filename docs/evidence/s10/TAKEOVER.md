# Unload after another writer takes ownership

[Candidate 1 review follow-up](TAKEOVER.json) · [Prior Sprint 10 package](CANDIDATE-2.md)

## Reproduction

Compiling the focused regressions against the unchanged Sprint 11 candidate 1 DLL `d08fb8306a0e2408e1999b24a2a6c7a33bebd649764b8b2de647138df7b97652` yielded 16/23. The new simulated replacement used the production eligibility condition. The suite included the two independent geometry failures described in the next draft. The other five failures covered the original replacement test with the faithful eligibility check, explicit observation, changed value alone, a settled descent and an absent view.

After a 0.5 m takeoff, removing the view and disabling restored the carrier to zero. With the new view over Y=2, a foreign 1.75 still left one release waiting and zero release notifications after 120 ticks and unload, with or without the setter observation. The fix checks the live carrier and setter observation before requiring placement. A takeover is relinquished on the next retry. An unreadable carrier, absent placement or uncertain support can still wait indefinitely. Same-view, changed scene, observed zero and same, different or stacked floor controls remain covered. A pending paid descent settles once. No placement or extra write is allowed on takeover.

## Game observations

The harness temporarily detaches the view of the living entity during disable, creates a real replacement on the same strip and writes its own 1.75 m before retry. It checks the carrier before undoing its own effect. It then exercises an independent ordinary missing-view unload and replacement. The plus-two-metre storey change and an unobserved value change are offline cases.

| Stack | Hook observed | Pending at write | Preserved m | Takeover releases | Ordinary releases | Unload | Walk miss m |
|---|---|---|---:|---:|---:|---|---:|
| Flight | True | True | 1.75 | 1 | 1 | True | 0.04639 |
| CotW | True | True | 1.75 | 1 | 1 | True | 0.02039 |

Both turn trials rechecked paid landing, obstruction, Stop and Wings loss. The floor scenarios retain the original TR2 misses. The first additional exit targeted the takeoff point and missed by 0.3088 m. The second targeted clear aisle farther from the group at X=24.0, Z=4.5. This is a separate walk after a separate landing. No vanilla motion or tolerances changed. The final draft compares matched never-flown controls on the combined build.

## Build and attempts

Windows `scripts/Test.ps1` passed 592 / 7 / 85 (behavior, build inputs, transactions) on `0bb1f17db0dafd5e2ddd830c84a551ef07db43ae`. Log SHA-256 `d350d843bb247873e06b7fa146233e3ed636123d383b1d3e240f87243d611565`. Product SHA-256 `b7a95f037136e3d81cbf5a62285a7f6dc35dafd59a244b172e47cefa6872c8b6`. Harness SHA-256 `5fdbc4710118a5cfbf4d9f81bd7bc68585270406cf57576f4c759935d0b8f366`. The JSON identifies the exact source and artifacts per attempt. A row with no result provides no gameplay evidence.

Flight means Flight alone. CotW adds Call of the Wild 1.14.4c-2.1. These isolated fast-start runs used injected inputs and native game commands. No hardware signoff. Every run including unsuccessful attempts restored the disposable copy, matched the original owner digest and released the shared reservation. Pro reviewed the prior candidate. Independent review of these changes remains pending.

| Run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T055320Z-r01-floor-guard | Flight | b9947e7 | 19/22 | failed floor: TR2-ground, floor: TR2-ordinary, floor: TR2-exit |
| 20261217T055725Z-r01-floor-guard | Flight | 0bb1f17 | 20/22 | failed floor: TR2-ground, floor: TR2-low |
| 20261217T055934Z-r01-floor-guard | CotW | 0bb1f17 | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T060205Z-s10-floor-turn-open | Flight | 0bb1f17 | 13/13 | passed  |
| 20261217T060355Z-s10-floor-turn-open | CotW | 0bb1f17 | 13/13 | passed  |
