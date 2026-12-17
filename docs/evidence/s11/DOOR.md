# Sprint 11 · live clearance and the closed door

**Build scope.** This record precedes the change from the eastern light to the central carpet. See [the final bounds](INTERVALS.md#runner). The top draft records the final DLL trials separately. The later change affects the mansion catalog and names the second chandelier in refusals.

The integrated probe checks the same catalog on preview, commitment and travel. Native placement and contact can veto a surveyed grant. The new reason identifies the mansion chandelier. The evidence below uses metres. A failed check keeps the entire attempt red even when other measurements from the run are useful.

## No credit for timeout

Before correction a stuck order with the door still closed passed the extracted candidate 1 verdict, despite `ended=false`. This was an offline negative replay. Both original game commands did finish. The new regression also rejects crossing, temporary opening, pending moves and lingering motion. `DoorTrial` now records the farthest X of both entity and view and latches any opening. The command must end naturally on this side, with no remaining movement, before any cleanup.

| Stack | Closed throughout | Door X | Furthest X | Ended | Moving | Queued | Interrupted for cleanup |
|---|---|---:|---:|---|---|---|---|
| Flight | True | -48.6940 | -50.9306 | True | False | False | False |
| CotW | True | -48.6940 | -50.9054 | True | False | False | False |

## Palace

Both independent [grid admissions](INTERVALS.md) are mandatory on the same build as the flight. The original 0.050894 m atrium airborne miss remains a failure. Landing error below is full 3D distance from the requested ground target. Arrival is the airborne XZ error. The current atrium task is a stationary hover on the western side. The old crossing failed and is no longer authorized for high flight.

| Stack | Strip | Travel | Peak vertical error | Arrival | Landing | Released carrier | Ended |
|---|---|---:|---:|---:|---:|---:|---|
| Flight | Gallery | 8.00092 | 0.000000 | 0.000919 | 0.000919 | 0.00000 | True |
| Flight | Atrium hover | 0.00000 | 0.000000 | 0.000000 | 0.000184 | 0.00000 | True |
| CotW | Gallery | 8.02097 | 0.000000 | 0.020973 | 0.020973 | 0.00000 | True |
| CotW | Atrium hover | 0.00000 | 0.000000 | 0.000000 | 0.000184 | 0.00000 | True |

The earlier `28e232c` trials at X −60.0 measured 0.042599 m and 0.057980 m. The latter exceeded 5 cm. The live result and the earlier failure prompted [the reduced boundary](INTERVALS.md#atrium). On `d514d83` the western hover remained at 2.5 m. A fresh native move to the old point had to stop before moving. The larger grid remains a survey only.

On the first CotW floor run, `065113Z`, the character released once and unloaded. Its subsequent walk after unload missed by 0.050520 m, so the view check failed. The unchanged repeat `070149Z` measured 0.047040 m and passed that check. Both attempts had separate TR2 misses. Every final takeover trial left the other writer at 1.75 m with one release. The two no-result launches in this table failed at Steam startup, before the scenario ran.

Flight · Target [-60.0, 1.44, -6.75] at 2.5 m from [-61.5, 3.9398, -6.75]. The native order ended with a maximum excursion of 0.000000 m, 0 rolls, 0 Flight orders and a live unverified-interior refusal.

CotW · Target [-60.0, 1.44, -6.75] at 2.5 m from [-61.5, 3.9398, -6.75]. The native order ended with a maximum excursion of 0.000000 m, 0 rolls, 0 Flight orders and a live unverified-interior refusal.

## Ground movement after release

TR2-low uses a supplied two-point path. TR2-ordinary, TR2-exit and the gallery return use native routing. Requested point, snap, last observed path endpoint and stop are independent observations. The [data](DOOR.json) include the preceding landings. Ground controls in the final draft start from these release coordinates.

| Stack | Case | Start | Target | Snap | Path end | Actual stop | XZ miss |
|---|---|---|---|---|---|---|---:|
| Flight | Gallery | [-44.0009, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.6612, -2.9053] | [-36.0463, 1.44, -2.905] | 0.07184 |
| CotW | Gallery | [-44.021, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.6612, -2.9053] | [-36.0045, 1.44, -2.9053] | 0.05544 |
| Flight | TR2-low | [25.5094, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4616, 1.3815, 4.5] | 0.03841 |
| Flight | TR2-ordinary | [25.5118, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4402, 1.3815, 4.5] | 0.05981 |
| Flight | TR2-exit | [25.5254, 1.3822, 4.4999] | [24.0, 1.3827, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.623, 4.5] | [24.0188, 1.384, 4.5] | 0.01881 |
| CotW | TR2-low | [25.5477, 1.3822, 4.4998] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4388, 1.3815, 4.5] | 0.06118 |
| CotW | TR2-ordinary | [25.5078, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4588, 1.3815, 4.5] | 0.04118 |
| CotW | TR2-exit | [25.5046, 1.3822, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.623, 4.5] | [24.0094, 1.384, 4.5] | 0.00938 |
| CotW | TR2-low | [25.5097, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4478, 1.3815, 4.5] | 0.05223 |
| CotW | TR2-ordinary | [25.5063, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4415, 1.3815, 4.5] | 0.05847 |
| CotW | TR2-exit | [25.5264, 1.3822, 4.4999] | [24.0, 1.3827, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.623, 4.5] | [24.0089, 1.384, 4.5] | 0.00892 |

## Tomb level one

Each direction first ran on foot before any takeoff. The trials then used 0.5 m flight. The vertical standard remains the difference from the low ray, after removing the requested altitude. The sphere column is an independent diagnostic. The height of the support under the sphere starts changing while the central ray can still be on the slab. This occurs on foot too. No forced placement, geometry override or wider tolerance was used. The sill remains outside the qualified crossing. This does not extend either approach.

The last five columns give world heights at peak ray error. The paired series in the JSON includes the peak frame, decimated frames and support labels. Entity and view vectors were recorded to four decimal places. The two error metrics use unrounded measurements.

| Stack | Direction | Height | Samples | XZ miss | Ray peak | Sphere peak | Ray Y | Sphere Y | Entity Y | View Y | Body top Y |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight | northbound | 0.0 | 52 | 0.00834 | 0.097748 | 0.00000137 | -7.96386 | -7.86611 | -7.86610 | -7.86610 | -6.06611 |
| Flight | northbound | 0.5 | 54 | 0.02521 | 0.094819 | 0.00000206 | -7.96386 | -7.86904 | -7.36900 | -7.36900 | -5.56904 |
| Flight | southbound | 0.0 | 57 | 0.03690 | 0.097483 | 0.00000313 | -7.96386 | -7.86638 | -7.86640 | -7.86640 | -6.06638 |
| Flight | southbound | 0.5 | 57 | 0.01938 | 0.089273 | 0.00000256 | -7.96386 | -7.87459 | -7.37460 | -7.37460 | -5.57459 |
| CotW | northbound | 0.0 | 53 | 0.03777 | 0.098655 | 0.00000167 | -7.96386 | -7.86521 | -7.86520 | -7.86520 | -6.06521 |
| CotW | northbound | 0.5 | 56 | 0.01218 | 0.099910 | 0.00000173 | -7.96386 | -7.86395 | -7.36400 | -7.36400 | -5.56395 |
| CotW | southbound | 0.0 | 59 | 0.02231 | 0.098253 | 0.00000146 | -7.96386 | -7.86561 | -7.86560 | -7.86560 | -6.06561 |
| CotW | southbound | 0.5 | 58 | 0.02419 | 0.097817 | 0.00000095 | -7.96386 | -7.86604 | -7.36600 | -7.36600 | -5.56604 |

## Build and attempts

Windows `scripts/Test.ps1` passed 608 / 7 / 85 (behavior, build inputs, transactions) on `d514d8393003a3b31e162277a062a4ef545c64e5`. Log SHA-256 `cd852c7f91d9f8d8ac94cb465e61c1175ffaab74eb42d304af3b0047fd031643`. Product SHA-256 `aabfd9aaaed494d13ce3ea97f8e1ab3720233171f26cdefa09d827cf89aaa3f1`. Harness SHA-256 `a7c66ba3bf5f779f536ee99b8274e8dd3fe785fe582324ec352a66b72a071d3b`. The JSON identifies the exact source and artifacts per attempt. A row with no result provides no gameplay evidence.

Flight means Flight alone. CotW adds Call of the Wild 1.14.4c-2.1. These isolated fast-start runs used injected inputs and native game commands. No hardware signoff. Every run including unsuccessful attempts restored the disposable copy, matched the original owner digest and released the shared reservation. Pro reviewed the prior candidate. Independent review of these changes remains pending.

| Run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T062622Z-r01-galleries | Flight | 28e232c | 0/0 | incomplete  |
| 20261217T062655Z-r01-galleries | Flight | 28e232c | 18/19 | failed access: landing |
| 20261217T062824Z-r01-galleries | CotW | 28e232c | 17/19 | failed access: landing, room: atrium flight |
| 20261217T063015Z-r01-floor-guard | Flight | 28e232c | 19/22 | failed floor: TR2-ground, floor: TR2-low, floor: TR2-ordinary |
| 20261217T063227Z-r01-floor-guard | CotW | 28e232c | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T063501Z-r01-other-rooms | Flight | 28e232c | 11/11 | passed  |
| 20261217T063630Z-r01-other-rooms | CotW | 28e232c | 11/11 | passed  |
| 20261217T063822Z-r01-arch-audit | Flight | 28e232c | 0/0 | incomplete  |
| 20261217T063855Z-r01-arch-audit | Flight | 28e232c | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T064009Z-r01-arch-audit | CotW | 28e232c | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T064144Z-r01-throne-survey | Flight | 28e232c | 7/7 | passed  |
| 20261217T064235Z-r01-throne-survey | CotW | 28e232c | 7/7 | passed  |
| 20261217T064538Z-r01-galleries | Flight | d514d83 | 19/20 | failed access: landing |
| 20261217T064710Z-r01-galleries | CotW | d514d83 | 19/20 | failed access: landing |
| 20261217T064904Z-r01-floor-guard | Flight | d514d83 | 20/22 | failed floor: TR2-ground, floor: TR2-ordinary |
| 20261217T065113Z-r01-floor-guard | CotW | d514d83 | 19/22 | failed floor: TR2-ground, floor: TR2-low, floor: view replacement |
| 20261217T065345Z-r01-other-rooms | Flight | d514d83 | 11/11 | passed  |
| 20261217T065514Z-r01-other-rooms | CotW | d514d83 | 11/11 | passed  |
| 20261217T065705Z-r01-arch-audit | Flight | d514d83 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T065819Z-r01-arch-audit | CotW | d514d83 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T065954Z-r01-throne-survey | Flight | d514d83 | 7/7 | passed  |
| 20261217T070045Z-r01-throne-survey | CotW | d514d83 | 7/7 | passed  |
| 20261217T070149Z-r01-floor-guard | CotW | d514d83 | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
