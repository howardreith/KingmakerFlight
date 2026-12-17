# Sprint 11A · Measured airspace and the parent build

[Catalog](../../../src/KingmakerFlight/Core/RoomBook.cs) · [Decision and validation](../../../src/KingmakerFlight/Core/Airspace.cs) · [Regressions](../../../tests/KingmakerFlight.Tests/AirspaceTests.cs) · [Measurements](AIRSPACE.json)

This draft adds data and an offline decision without connecting them to flight. All native runs below used [the corrected Sprint 10 product](https://github.com/howardreith/KingmakerFlight/blob/656c0186a55f7876cb5616d568b63ffd19c7bb84/docs/evidence/s10/CANDIDATE-2.md), DLL SHA-256 `9f45202683b84f05f75f64010087f5427e01e949859c5e72bfb6cdf776182390`. The final 11A assembly contains unused code and has a different hash. Both switches were off. Flight alone and Flight with Call of the Wild 1.14.4c-2.1 used the isolated fast-start fixture. These are lab observations, including commands from the harness. No physical acceptance or general indoor clearance.

## Evidence and scope

The [original survey](https://github.com/howardreith/KingmakerFlight/blob/f83204f82a307caae1f8c8276720cbf25c0e5b4b/docs/research/KF-RESEARCH-01.md#5--recommendation) found flat lighting planes in only 26.6% of 9,804 indoor cells. [Triangle measurements](https://github.com/howardreith/KingmakerFlight/blob/04b1b0912ae1f7e79eba647fb8d8b803df045475/docs/evidence/r01/MESH-POINTS.md) show why box hits alone are inadequate. The new survey filtered walkable snaps within 0.12 m for initial discovery. The independent grids checked 0.05 m, floor identity, structural height and placement. No dormant object is enabled. The harness uses temporary mesh references in its own layer then destroys the probes. Images, mesh details and raw captures stay local.

All boundaries are inclusive world metres, X then Z. Y refers to the supporting floor. Exact area, part and both scene identifiers are in the catalog. High access requires the **whole** footprint inside one grant. The rules use an expanded rectangle for a swept restriction. The square corners are conservative. Fixed maxima are world Y. Subtract the listed margin before comparing to support plus mechanical altitude, actual lift and scaled body height. The margin reserves more than the 0.25 m native lift allowance in addition to measuring lift, or 0.24 m at the already lower stair. Mechanical range and live collision checks still apply. All entries are developer-reviewed for this bounded trial, pending Pro. Other indoor and unresolved space keeps the provisional 3 m body-top limit.

| Site | X | Z | Floor Y | Cap Y minus margin | Intended effect |
|---|---|---|---|---|---|
| Gallery | −46 to −20 | −4.25 to −1.5 | 1.41–1.47 | 7.31 − 0.30 | Raised on carpet |
| Atrium | −62.5 to −59.25 | −7.5 to −6 | 1.41–1.48 | 9.43 − 0.30 | Raised on outer ring only |
| Atrium doorway | −49.5 to −47.9 | −4.65 to −1.05 | 1.25–1.35 | 6.60 − 0.30 | Restriction only |
| South approach | −2.5 to 0 | −54.5 to −52.5 | −8 to −7.93 | −3.25 − 0.26 | Manual upper bound |
| Stone arch | −2.5 to 0 | −52.5 to −50 | −8 to −7.8 | −3.65 − 0.26 | Restriction only |
| North approach | −2.5 to 0 | −50 to −47.75 | −8 to −7.93 | −3.25 − 0.26 | Manual upper bound |
| Watchtower | 14.5 to 17.25 | −3.85 to −0.5 | −0.2 to 0.35 | 4.05 − 0.30 | Restriction only |
| Tavern stair | −1.25 to 1.25 | −0.75 to 4.75 | −0.05 to 2.65 | 3.23 − 0.24 | Restriction only |

### Gallery

Palace central carpet by the fountains. The room survey found 11,657 palace columns. The second grid inside this patch has 2,404 points including 1,144 offset centres. All snaps were within 0.00001 m. Every floor was at 1.44002 with the triangle at 7.31257. The game view and the level view show the carpet clear of the fountain bowls. For the comparison use (−36, −2.85) to (−44, −2.85). The 1.8 m body with 0.5 m radius can hover at 0.5 m. Sprint 10 refused 2.5 m on both stacks without a roll or order.

### Atrium

On the carpet beyond the statue, 176 additional samples put the floor at 1.43982–1.45378, max lift 0.01237 and lighting above at 9.43057. No grant near the statue or across the unsurveyed gap. These areas require separate entry.

### Door

The west double door has visible frame geometry around Y 6.61 and lower fittings on the closed leaves. It stayed closed from both approaches. In the entrance-side trial the game interaction reported success but the door stayed shut with a script restriction. Both navigation traces stopped at X −48.959. We did not unlock it. The earlier PA3 southern doorway would lead to a low chamber. The earlier PA4 location was off the walkable route. Neither qualifies a continuous passage.

### Stone

Level one of Vordakai’s Tomb has an open arch visible from both directions. There is **no** lighting plane here. The two small approach pads have a manually bounded inspection volume. Cross-sections of visible stone at Y −3.15 measured walls both sides in the north and a wall on the east in the southern opening. The west side opens into a room. The cutaway above the walls confers no permission. The cap stays 0.10 m below this inspected section before margin. The cap covers only the independently sampled, flat approaches. The first 0.25 m grid checked live contact and capsule clearance. A second 0.125 m grid checked 1,155 points with zero horizontal snap, including 357 at the south and 399 at the north. The arch gave 252 intersections, the lowest at −3.62663. The raised sill is limited separately. A 2.5 m hover puts the top near −3.664 on either approach, too high for the sill with the projecting centre stone. No height grant on the sill, level two or the hazardous VT6 plane.

The sill is **not fully qualified**. The low control reached both ends within 5 cm but the raw low-ray height error peaked between 8 and 10 cm. Independent sphere contact explains the lift to within 0.00001 m. The low-ray checks remain failed. The restricted crossing and approach pads require separate runtime verification.

### Platform

A 0.25 m grid found the Stag Lord watchtower platform at Y 4.08066 over the walkable strip, for example at (15.75, −2). A 0.5 m hover cleared its capsule and placement probes, while 2.5 m failed. This restriction cannot add outdoor access. SI048 still has no verified triangle and the earlier SL1 seam remains unqualified. The matched 9 m wide strip is separate.

### Stair

On the Capital tavern stair the fixed underside stays at Y 3.24 over supports at 0.009, 0.909, 1.773 and 2.464. The upper floor is a distinct map part near Y 26.76 with an underside at 29.95. The two parts have disjoint world X ranges in this variant. The same-X/Z stacked-floor case is an offline regression. No high grant in this building or Old Sycamore. All four named cave samples lacked a lighting hit.

## Baseline attempts

The first two return walks turned around after landing. The second pair started with aligned bearings. All four placed on the floor and all missed the return-walk endpoint. These rows and the low sill failures retain the original thresholds. Timing, actual view and contacts appear in the JSON where observed. The Steam failures produced no scenario result. All runs restored the copy and released the reservation.

| Run | Leg | Travel | Miss | Peak vs ray | Peak vs contact | Passed |
|---|---|---:|---:|---:|---:|---|
| 20261217T010948Z | timing: moving | 8.01819 | 0.01818 | 0.00000 | – | True |
| 20261217T010948Z | access: landing | 8.38575 | 0.06409 | 0.00000 | – | False |
| 20261217T011113Z | timing: moving | 8.00150 | 0.00150 | 0.00000 | – | True |
| 20261217T011113Z | access: landing | 8.36340 | 0.06131 | 0.00000 | – | False |
| 20261217T011557Z | timing: moving | 8.00892 | 0.00891 | 0.00000 | – | True |
| 20261217T011557Z | access: landing | 7.99481 | 0.05815 | 0.00000 | – | False |
| 20261217T011724Z | timing: moving | 8.02161 | 0.02161 | 0.00000 | – | True |
| 20261217T011724Z | access: landing | 7.98133 | 0.07226 | 0.00000 | – | False |
| 20261217T012721Z | arch: northbound | 5.24406 | 0.00627 | 0.09856 | 1.13248825e-06 | False |
| 20261217T012721Z | arch: southbound | 5.20588 | 0.04499 | 0.09945 | 2.74181366e-06 | False |
| 20261217T012828Z | arch: northbound | 5.21200 | 0.03805 | 0.08239 | 1.31130219e-06 | False |
| 20261217T012828Z | arch: southbound | 5.21286 | 0.03817 | 0.09535 | 1.25169754e-06 | False |

| UTC run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T010321Z-r01-room-survey | Flight | c7e7fa7 | 0/0 | incomplete  |
| 20261217T010355Z-r01-room-survey | Flight | c7e7fa7 | 7/7 | passed  |
| 20261217T010915Z-r01-room-baseline | Flight | cfa10a3 | 0/0 | incomplete  |
| 20261217T010948Z-r01-room-baseline | Flight | cfa10a3 | 12/13 | failed access: landing |
| 20261217T011113Z-r01-room-baseline | CotW | cfa10a3 | 12/13 | failed access: landing |
| 20261217T011557Z-r01-room-baseline | Flight | 6129020 | 13/14 | failed access: landing |
| 20261217T011724Z-r01-room-baseline | CotW | 6129020 | 13/14 | failed access: landing |
| 20261217T012227Z-r01-opening-survey | Flight | 7cdf4ad | 7/7 | passed  |
| 20261217T012721Z-r01-arch-audit | Flight | 4c9714d | 6/8 | failed arch: northbound, arch: southbound |
| 20261217T012828Z-r01-arch-audit | CotW | 4c9714d | 6/8 | failed arch: northbound, arch: southbound |

## Repeating the survey for another room

1. Pick the area variant in the test copy and a strip the party can reach on foot. Add a site to the **harness** survey, including the expected floor Y. Run the guarded `r01-room-survey` with the isolated fixture. Map an area first. A marker by itself cannot prove a room. Keep a separate row for each floor at the same X/Z.
2. Record the loaded area ID, part ID, map scene, support scene, mechanical floor Y and walkable snap. Discard samples across stairs, obstacles or a different support. Inspect the game view and look along the route. Try the actual door from each side. Record inaccessible pieces as exclusions. A ground route remains mandatory.
3. For a possible ceiling require a triangle crossing above the low contact. The harness checks both windings, then tests separate copies in a free physics layer. It destroys the copies before travel. A bounding box or absent ray is insufficient. Document the lowest coherent height, seams, gradients and uncertainties. Use a fixed world Y for a flat underside. Use a support-relative value only for evidence which follows the floor.
4. Bound a conservative contiguous patch in metres. Keep a narrow band around the observed floor Y. Check a second grid including exact edges and offset centres with `AuditBay`. Inspect the floor and independent placement casts, airborne capsule and shoulder width. Subtract an explicit margin and keep the most restrictive lower span. Do not expand to the full area or assume the neighbouring part matches.
5. Author a `Room` in `RoomBook` only after recording this evidence. Include a unique name, evidence reference, floor band, roof reference and margin. Verify the data using `scripts/Test.ps1` and the real catalog regression. The validator rejects a missing identity, reversed and non-finite bounds, unknown reference, incoherent height, duplicate name or overlapping grants on the same floor. Narrow restrictions can intentionally overlap. A stale scene or unsupported storey cannot select a grant.
6. Replay the same strip on the parent and candidate. Test both approaches, low and high orders, one wider body at the edge, a live obstruction, door state, natural landing and walking. Preserve every miss. Record X/Z bounds, absolute Y, margin, source and limitations in this inventory. Record unsuccessful placements without adding a coordinate-specific exception. Keep raw captures and engine data local.

The data is compiled into the normal DLL. No extra file is installed. The laboratory mesh probes are excluded from the player build.
