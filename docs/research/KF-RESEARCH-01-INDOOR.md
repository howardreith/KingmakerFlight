# KF-RESEARCH-01 · Native floor changes and exact lighting surfaces

**The placement hazard is present at VT6. The named open-sky control failed.** Do not use these trials to certify indoor clearance. Four independent flights put the character about 6.05 m above the requested altitude during ordinary movement under the Vordakai plane. Both entity and view changed. At TR2 a stationary hold was accurate but calling the native standing placement again put the character 7.6521 m too high. SL1 had a separate centimetre-scale ground-contact error. The strict three-point comparison in [the plan](KF-RESEARCH-01.md) remains unqualified.

This is harness and measurement work only, based on [09C candidate 1](https://github.com/howardreith/KingmakerFlight/tree/d014665d136ad0b999a878e880e94155470640cf) on [#28](https://github.com/howardreith/KingmakerFlight/pull/28). All tested research builds have the same product SHA-256 as that ZIP. No ceilings, airspace data, movement changes, entitlement changes or installation. Pro review pending under the owner's standing exception.

## Tester warning and offline review

**Avoid VT6 during playtesting, even with both experimental options off.** The native movement casts changed the flyer's actual support surface on the 09C candidate 1 DLL. A separate induced standing placement preceded the recorded release at VT6 and TR2. These runs leave natural landing recovery after the jump unanswered. They do not test candidate 2.

The offline reader now checks this specific receipt's point observations, per-point verdicts, ordered phases, continuity, and induced samples separately from the passive measurements. TR2's passive hold passed. VT6 and the adjacent SL1 control were observed and failed. The named SL1 move missed its endpoint and its observation flag remains false. VT6 has 32 travel frames with actual paired plane hits. Each must explain the measured height using ray Y and sphere contact distance. The first stationary travel frame and passive holds legitimately lack fresh casts.

| Independently altered copy | Reader at 020df6b | Revised reader |
|---|---|---|
| Unchanged record | exit 0 | exit 0 |
| Remove VT6 after hold and recompute summary | exit 0 | rejected |
| Clear VT6 columns 10 through 13 | exit 0 | rejected |
| Mark TR2 unobserved | exit 0 | rejected |

The original record is unchanged. Offline success means the reader preserves the failed **10/14** game result. Eleven invalid variants are also exercised inside the script. No new game run or gameplay changes for this review.

## Flying-unit observation

[Sanitized samples](../evidence/r01/placement.json) · `20261216T060244Z-r01-airborne-floor` at `4e7a6f69051046a1e74b85f871b4222da1aaae26`. **10/14, failed.** The flight source check required the flyer's own active, bound Wings on takeoff and through flight. The isolated lab used the fast-start fixture without other gameplay mods, no unsourced override, both experiments off. The harness loaded each area without saving, placed the grounded actor, waited for its view and checked both positions against the sample.

The native placement methods ran normally. Scoped instrumentation intercepted their actual Unity casts for that view, recorded the returned hits and returned the same results. The separate floor ray starts 2 m above the surveyed low surface at each current XZ. It never starts at the airborne Y. Error is entity Y minus the measured low floor Y minus commanded height. The hold lasts 60 frames. The requested moves are 2 m. A shortfall beyond 5 cm leaves the move unqualified even if its travelled distance happens to be 2 m. A separate induced standing placement **after** the requested phases tests the risk of re-placement. It cannot change the passive hold verdict. The return to zero carrier is separate from returning to the original floor.

| Point | X | Z | Floor Y | Target X | Target Z | Travel | Short | Released | Release Y | Within 5 cm |
|---|---|---|---|---|---|---|---|---|---|---|
| TR2 | 27.5000 | 4.5000 | 1.3827 | — | — | — | — | yes | 9.0347 | yes |
| VT6 | -5.5000 | -61.9000 | -1.9792 | -5.5000 | -59.9000 | 1.9766 | 0.0237 | yes | 3.8883 | no |
| SL1 | -9.3000 | 0.5000 | 0.1815 | -11.1478 | 1.2654 | 2.0071 | 0.1401 | yes | 0.0327 | no |

The table selects the frame with the greatest absolute error in each phase. Ray counts and ranges cover that whole phase. An empty ray field means there was no new placement ray. The frame file gives the last actual hit and sphere distance in the sampled phase of each frame. Induced samples can share a frame with the last passive observation.

| Point | Phase | Samples | Peak frame | Floor Y | Entity Y | View Y | Command | Carrier | Error | Rays | Selected surfaces | Low hit Y | High hit Y |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| TR2 | takeoff | 1 | 640 | 1.3827 | 10.3827 | 10.3827 | 9.0000 | 9.0000 | 0.0000 | 1 | Floor | 1.3827 | 1.3827 |
| TR2 | hold | 60 | 641 | 1.3827 | 10.3827 | 10.3827 | 9.0000 | 9.0000 | 0.0000 | 0 | — | — | — |
| TR2 | induced | 1 | 700 | 1.3827 | 18.0347 | 18.0347 | 9.0000 | 9.0000 | 7.6521 | 1 | luster_04 | 9.0347 | 9.0347 |
| VT6 | takeoff | 1 | 971 | -1.9792 | 3.0208 | 3.0208 | 5.0000 | 5.0000 | 0.0000 | 1 | cave_floor_01 | -1.9792 | -1.9792 |
| VT6 | hold | 60 | 972 | -1.9792 | 3.0208 | 3.0208 | 5.0000 | 5.0000 | 0.0000 | 0 | — | — | — |
| VT6 | travel | 33 | 1054 | -1.9880 | 9.0574 | 9.0574 | 5.0000 | 5.0000 | 6.0454 | 32 | Black_Plane | 3.8883 | 4.0593 |
| VT6 | arrival | 20 | 1065 | -2.0055 | 8.8972 | 8.8972 | 5.0000 | 5.0000 | 5.9027 | 0 | — | — | — |
| VT6 | induced | 1 | 1084 | -2.0055 | 8.8883 | 8.8883 | 5.0000 | 5.0000 | 5.8938 | 1 | Black_Plane | 3.8883 | 3.8883 |
| SL1 | takeoff | 1 | 1329 | 0.1815 | 9.1815 | 9.1815 | 9.0000 | 9.0000 | 0.0000 | 1 | wooden_fort_base13:square_path_way | 0.1815 | 0.1815 |
| SL1 | hold | 60 | 1330 | 0.1815 | 9.1815 | 9.1815 | 9.0000 | 9.0000 | 0.0000 | 0 | — | — | — |
| SL1 | travel | 173 | 1412 | 0.0388 | 9.1608 | 9.1608 | 9.0000 | 9.0000 | 0.1221 | 27 | staglord_fort_01_chunk2_1_3, wooden_fort_base13:square_path_way | 0.0318 | 0.1828 |
| SL1 | arrival | 20 | 1563 | 0.0327 | 9.1251 | 9.1251 | 9.0000 | 9.0000 | 0.0924 | 0 | — | — | — |

- **TR2.** The takeoff used `Floor` and the passive 9 m hold stayed accurate. The induced placement selected `luster_04` at world Y 9.0347. Entity and view reached Y 18.0347 above the original 1.3827 m floor. Release left the entity on the chandelier. A passive hold alone did not cause the jump.
- **VT6.** At frame 1054, entity and view Y were 9.0574, floor Y was −1.9880 and the carrier was still 5.0000. The movement ray actually selected `Black_Plane` at Y 4.0510 and the subsequent sphere contributed about 0.0064 m. That is a change of support under the unit, independent of camera or render geometry. The peak across four attempts ranged from 6.0454 to 6.0455 m. At release the entity was still on the plane.
- **SL1.** In 055408 the 2 m move reached within 0.0331 m. The downward ray selected the lower ground, while the sphere remained on the wooden edge. The error reached 0.1244 m. A specified straight native leg in 055800 also left the selected strip. For the final diagnostic, no bearing out of 180 at the named starting point had level support across the 40 cm survey width within ±0.025 m of the start. This is a setup screen, separate from the unchanged ±0.05 m flight criterion. The ordinary move finished 0.1401 m to the side. Neither this route nor the earlier completed route can serve as a passing open-sky control.
- **Supplementary control.** A separately labelled point 0.5 m away had one qualifying bearing. It travelled 2.0009 m, ending within 0.0009 m. At frame 1682 the floor ray and movement ray agreed at Y 0.0693. The sphere still touched the wooden strip. Its distance 0.17887 produced a 0.07113 m lift. The result failed. A 40 cm lane does not cover the entire contact footprint. This trial does not substitute for SL1. The lab's reversible bystander list isolated the alarm encounter and restored the 60 set-aside characters.

**Replay.** Run `powershell -NoProfile -File scripts/runtime/Test-IndoorEvidence.ps1 -evidencePath docs/evidence/r01/placement.json` to recompute frame continuity, height errors and failed-control status from the published samples. The analysis also rejects a missing point, a duplicate ID, an altered entity height, a frame gap and an invented pass. This is offline analysis, separate from the game verdict.

## Dormant lighting surfaces

[All 106 rows, including the miss and the ten winding controls](../evidence/r01/MESH-POINTS.md) · `20261216T055002Z-r01-mesh-points` at `ca5006863b42af55ad0548c08b48d51fc3dbe5ce`. **18/18 checks.** The measurements come from this exact harness. Later changes on the branch concern the flight experiment alone.

Using the existing dormant census, filter non-unit disabled or inactive objects named for ceiling or lighting setup. Keep the original body-column overlap and height band for the broad search. Group by transform, preferring the collider's shared mesh and otherwise the renderer mesh. Duplicate the transform chain on empty objects and give the leaf a temporary mesh collider. Never activate the source. A per-area search found unused layer 28. No other scene collider used it. Cast only on that layer at the exact XZ, up from 0.2 m above the measured floor and down from 1 m above the object's bounds. Require the copy's own collider and a triangle inside the box height interval, allowing 1 mm for floating-point comparisons. A box alone is a miss.

Both inactive 5 m quads passed in every area, each from only the expected side. All 101 actual hits came from below. Temporary objects were disabled immediately and destroyed, including the test meshes but never a borrowed mesh. Each area then checked for surviving objects and colliders on the layer. Old Sycamore L1 produced no candidate at OS1–OS4.

| Sample | Actual triangle above measured floor | Interpretation |
|---|---|---|
| PA1–PA5 | 6.013, 3.650, 3.498, 3.533, 8.833 m | Different room planes meet near a doorway. A single area-wide cap would misrepresent them. |
| TV1–TV6 | 3.214–3.240 m | Local candidate, including the doorway. A plane does not certify clearance along a path. |
| VT6 | 6.178 m | Dormant RoomNine lies above the active placement hazard. |
| Stag Lord indoor | 89/90 cells, 3.349–5.356 m | Renderer-only surface. SI048 overlaps the box but both rays miss. |
| Old Sycamore L1 | 0/4 candidates | Negative control. Missing geometry cannot establish unlimited airspace. |

**PA3 review.** The local upward and level views show the decorated door and surrounding framing. They give no basis for reading the inactive bake plane as the arch underside. Its 3.498 m hit is about 1.3 m below the earlier roughly 4.8 m arch observation. The adjacent PA5 plane is 8.833 m high. A triangle is real evidence of authoring geometry, insufficient evidence of navigable headroom. No production data was generated.


## Decision and smallest next experiment

Do not infer safe height from dormant geometry alone. A guard against adopting an overhead surface is needed before a production indoor trial. For the next diagnostic, pair native grounded and airborne traversal along the same measured centreline and record support across the full placement-sphere footprint, including lateral drift. Use a wide continuous open-sky slab clear of seams across the entire swept width. Match grounded and airborne start, target, speed and direction. Compare each footprint and endpoint against a low reference ray before repeating the pair at the SL1 seam. A clean control must meet the original ±0.05 m across the whole movement. Retain VT6 as the positive hazard and TR2 as a distinct standing-placement case. Review the PA3 doorway manually before any limit is authored.

## Reproduction and receipts

Use the existing Flight native gate in the isolated lab, scenarios `r01-airborne-floor` and `r01-mesh-points`. Branch registration requires the named controls. `054446` ended at startup with the Steam library error before any result. `054508` rejected all three takeoff positions because forcing placement before the native view caught up restored the old positions. `054837` recorded the first VT6 jump but combat interrupted SL1. Later rows preserve the surface and endpoint failures above. The mesh measurements passed on `ca50068`. The point gate failures are retained, including at the final research source. No native result is inferred from a successful build. Every attempt passed the inventory, copy restoration and reservation release checks.

Windows suites on the last tested source passed 572 behavior, 7 build-input and 85 transaction checks. Gate log SHA-256 `7ce1f52a513e19daf114054bab69803ac4e4964826c22546bea70f4c8496c84a`. [Per-point mesh table](../evidence/r01/MESH-POINTS.md).

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T054446Z-r01-airborne-floor` | 69a43a3 | Flight | 0/0 | incomplete |
| `20261216T054508Z-r01-airborne-floor` | 69a43a3 | Flight | 3/12 | failed |
| `20261216T054837Z-r01-airborne-floor` | ca50068 | Flight | 9/12 | failed |
| `20261216T055002Z-r01-mesh-points` | ca50068 | Flight | 18/18 | passed |
| `20261216T055408Z-r01-airborne-floor` | d26684f | Flight | 10/12 | failed |
| `20261216T055800Z-r01-airborne-floor` | 57cb2ca | Flight | 9/12 | failed |
| `20261216T060244Z-r01-airborne-floor` | 4e7a6f6 | Flight | 10/14 | failed |

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 69a43a3 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | a24c2b45e5c23b9f1604df3d5fb97bdf2c542edd2012b6746d7e8d38720c502b |
| ca50068 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 88707ffac52713a3cb112688af24b8547cdd58756bfb335b1d6985aac7844d46 |
| d26684f | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 5b7a1e721a769b7fcd807091b5d6d0ccdff9b2c36ccd5bc1d7ae6f060eeba8c3 |
| 57cb2ca | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | ac9333cf80fe3cfdda7126533e0245b007425ba138934d1eb294982ec99c117b |
| 4e7a6f6 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 53cefb19b31e1ef1e225be5bf6cd7172d3ab9994a22d29894602af4f3af34f48 |
