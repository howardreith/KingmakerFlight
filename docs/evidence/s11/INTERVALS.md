# Sprint 11 · clearance over the actual intersection

## Regression

Against the reviewed candidate 1 product, the whole Watchtower descent and the gallery exit were refused while the identical split routes passed. Two of the seven failures in the 23-test combined pre-fix replay were these clearance decisions. The other five concern release, covered by [the ownership record](../s10/TAKEOVER.md).

`Room.ClipFootprint` clips the floor band and both horizontal axes to segment parameters. Hazard bounds expand by the radius. High-room permissions shrink by it. Clearance is linear in each clipped span, so its minimum is at an end. The uncovered indoor 3 m limit is checked at the highest uncovered relative top, including the limit just outside an endpoint grant. The catalog forbids overlapping grants on the same floor. A change of support scene, room identity or outdoor classification cannot bridge grants. Live placement checks still take priority when integrated in #32.

| Body top with radius 0.5 m | Limiting location | In either direction |
|---|---|---|
| Tower 3.80 → 3.70 | Z −4.35 at 3.705 vs 3.75 | Allow |
| Tower 4.00 → 3.74 | Z −4.35 at 3.753 vs 3.75 | Refuse |
| Gallery 3.08 → 2.98 above floor | X −45.50 at 2.985 vs 3 | Allow |

The offline tests use the shipped keys and 101 subdivisions, plus radius changes, exact edges, thin spans, stacked floors, fixed and support-relative roofs and discontinuities.

## Admission and limitations

Collection and admission have separate mandatory checks. `RoomAdmission` needs every expected position in order and independently checks scene identity, surface, height band, normals, snap, sphere contact, placement and finite overhead. The corruption tests include the wrong variant, wrong part, missing map, wrong floor, steep or unsupported contact, 5.01 cm snap, missing or invalid lift, failed cast, low or absent roof and misplaced rows. A missing sample cannot be replaced with a duplicate. These are prerequisites for authoring the static bounds. They do not replace the live probes.

The palace checks admitted 2,404 carpet and 176 atrium samples. The return walk still missed. Tomb approach checks admitted 357 and 399 columns. The flat-floor tolerance remains 5 cm. In the matched sill run both never-flown walks and both flights failed over the lip. The stone opening remains unqualified. The two approaches do not authorize the sill.

## Atrium

The integrated follow-up on `28e232ce5c951cbbd6a41e3574136e4e3812b683` reproduced the short airborne arrival. The requested point was (−60, −6.75) in XZ and the path endpoint was (−60, −6.7851). On Flight alone `20261217T062655Z-r01-galleries` stopped 0.042599 m from the requested point. With CotW `20261217T062824Z-r01-galleries` stopped 0.057980 m away and failed. The original 0.050894 m miss stands. This is distinct from vertical drift. Neither repeat varied in altitude by more than 0.000001 m.

Withdraw the eastern metre of this grant. Its X bounds are now −62.50 to −60.25. A half-metre footprint can centre no farther east than −60.75. The surveyed height, support band and Z bounds stay unchanged. The larger grid continues to be checked, but grants no permission outside the reduced bounds. The intended use here is a stationary climb in the western bay. The old target gets the ordinary provisional indoor limit. No vanilla path, stopping distance or tolerance has changed.

## Runner

The final high grants in Jamandi’s throne room are on the **central carpet**. The east aisle below is a retained experiment. Neither of its bays still grants altitude. Its overhead restriction remains.

In the exploratory native runs the eastern return missed by 6.39 and 6.40 cm. A second pair on the western edge missed on the outward trip. The alternative location was measured on the same floor in `20261217T073347Z-r01-throne-survey` and exercised in `20261217T073520Z-r01-carpet-track`. Eight ordinary low flights stayed within 5 cm of the target and the low ray. These were low-only discovery measurements on the preceding DLL.

The high strips span X 19–21.5, at Z 9.5–11.625 and 16.25–18.25, with floor band 1.39–1.46. The separate grids cover 1,435 and 1,353 points. Lowest measured overhead was 14.7725 m south and 17.8055 m north. The much lower authoring cap of world Y 9.6 less 0.30 m admits 5.5 m at the feet of the tested human. The real suspended ring spans X 19.013–21.387 and Z 12.7672–15.1045. Its visible bounds begin at Y 8.4521. A triangle at X 20.5, Z 13.125 returned Y 8.66013 even though the native capsule was clear. The catalog restricts X 19–21.5, Z 12.75–15.125, floor 1.35–1.48, to Y 8.40 less 0.30. The full footprint still has to fit a high bay and native contacts can always veto it.

## Aisle

**Historical only. Both grants described here were withdrawn.**

Jamandi’s throne room, east aisle. At X 27.5, Z 4.5 the floor is at world Y 1.38266. A tall capsule overlaps the suspended light. Both the triangle and high placement ray identify a surface at 9.03472. Its measured lower bound is 8.9315. The restricted footprint covers X 27.25–29.75 and Z 3.25–5.875 with an 8.90 roof and 0.30 m margin. The ordinary low route remains subject to the unverified-interior limit.

The only high grants here are X 26.5–28.25, Z 0.5–2.75 and 6.375–8.75, support Y 1.35–1.42. The authoring cap is deliberately below measured overhead at world Y 10.10 less 0.30 m. Clearance at the endpoints does not imply permission to cross at height. Table units are metres at 6.25 cm grid spacing. A full passage trial requires the integrated product.

| Stack | Bay | Columns | Floor Y | Max absolute lift | Min overhead Y | Max snap |
|---|---|---:|---|---:|---:|---:|
| Flight | south | 1073 | 1.38154–1.40626 | 0.02148 | 15.0069 | 0.00000 |
| Flight | north | 1131 | 1.36143–1.40626 | 0.02219 | 15.0069 | 0.00000 |
| CotW | south | 1073 | 1.38154–1.40626 | 0.02148 | 15.0069 | 0.00000 |
| CotW | north | 1131 | 1.36143–1.40626 | 0.02219 | 15.0069 | 0.00000 |

## Build and attempts

Windows `scripts/Test.ps1` passed 606 / 7 / 85 (behavior, build inputs, transactions) on `eaa084f66f6a29141ff64981036bf0f973b40b11`. Log SHA-256 `d282b3d2217c065008a1956155f157c3a420f457c9590e6f38d25e791aa87bf6`. Product SHA-256 `6fe639f90e3284309132e5e0eb9c0316ad4eb9e1d234491739c5643073ea6893`. Harness SHA-256 `fd834b98a11e2e18ea960f7efa5e8e99cfd74079f62a0080c1f2facdb442b04c`. The JSON identifies the exact source and artifacts per attempt. A row with no result provides no gameplay evidence.

Flight means Flight alone. CotW adds Call of the Wild 1.14.4c-2.1. These isolated fast-start runs used injected inputs and native game commands. No hardware signoff. Every run including unsuccessful attempts restored the disposable copy, matched the original owner digest and released the shared reservation. Pro reviewed the prior candidate. Independent review of these changes remains pending.

| Run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T061017Z-r01-arch-audit | Flight | b6a537b | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T061130Z-r01-throne-survey | Flight | b6a537b | 4/4 | passed  |
| 20261217T061221Z-r01-room-baseline | Flight | b6a537b | 15/16 | failed access: landing |
| 20261217T061913Z-r01-throne-survey | Flight | eaa084f | 7/7 | passed  |
| 20261217T062004Z-r01-throne-survey | CotW | eaa084f | 7/7 | passed  |
