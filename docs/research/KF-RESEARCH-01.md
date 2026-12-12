# KF-RESEARCH-01 · Ceiling heights in Pathfinder: Kingmaker

Research only: no product change, no flight restriction and no re-basing guard implemented. The product DLL built from
this branch is byte-identical to the current release, 0.1.2 (`73a07e90…`, after `main` was merged in; before that, to
0.1.1); the branch adds test-only harness scenarios, this report, reduced
evidence and the offline analysis scripts. **Revision 2** (owner review of PR #18): corrected obstruction statistics,
a valid dormant-geometry measurement with positive controls (which changed the answer to Q1), complete survey tables,
strict completeness checks, and the floor, column and still discrepancies. **Revision 3** (independent review of
`8ffc21f`): the dormant evidence reconciled cell by cell with the survey grid, complete reload validation with an explicit
comparison capability, corrected candidate denominators (15 indoor parts; 26.6% flat-plane against 33.6% any-lighting-
object coverage) and tavern ranges, the floor source recorded, and the stills judged apart from the numbers. After
Sprint 06 landed, `main` was merged in and the final harness ran once per scenario (S″, P″): both passed every required
check and reproduce the findings. §6 lists every change.

Evidence status: **sufficient to choose the design direction (interiors need a per-part limit that Flight owns; live
collision is a local-obstacle layer); partial for the dormant lighting-setup surfaces as seeds (box-based coverage, exact
surfaces untested), the capsule detector's accuracy, the re-basing guard and the size of the authoring job. The
revision-2 and revision-3 harness checks have run natively and passed (S″, P″)** (§5–6). The independent review's
last pass still rates corrections 2, 3 and 5 partial, on validator hardening against export faults and edited
evidence; none of its open findings occurs in the original runs or changes a published number from them (§6, Review).

**Owner decision (2026-12-11).** Revision 3 is accepted as sufficient for future sprint planning, and PR #18 is merged.
- The open validator findings (§6, Review: the sixth re-confirmation) are accepted as **non-blocking technical debt**.
  They are documented here and in [`codex-review-r3-final6.md`](../evidence/r01/codex-review-r3-final6.md). Close them
  before these tools are used to generate production data automatically (for example per-part limits fed to the
  product without review).
- Two experiments remain **outstanding prerequisites**, not done here (§5, Next experiments):
  1. **Exact-surface validation** of the dormant lighting-setup planes. It must pass before any sprint that seeds
     per-part authored vertical limits from those planes.
  2. **The flying-unit floor-jump (re-basing) experiment** at TR2, VT6 and SL1. It must run before any sprint that
     enables or extends flight indoors, and its result decides whether the re-basing guard is mandatory.
- No release, version change, gameplay change or follow-up experiment is part of this research.

Game: Pathfinder: Kingmaker 2.1.7b in the lab's isolated copy, `Assembly-CSharp.dll` `3b6450ff…5afb` (MVID
`07fa1e4d…`), matching `references/game-identity.json`; loader UMM 0.33.0.0 runtime / 0.31.1 compile pin, Harmony12
1.2.0.1 (`aa1cd483…`). Baseline `main` = `8954315856c8cd67a7ffeef1c8cc4872a1e0bf5a` (charter v1.2); `main` merged in
at `a749ca2` (Sprint 06, `85f739a`) and `3c86cc0` (0.1.2 metadata, `9ac4e15`).

Evidence IDs:
- **S** = survey `20261211T064032Z-r01-ceiling-survey`: inventory and a 15,498-cell headroom grid over 13 areas, plan
  stills. Complete; the survey tables are built from it.
- **S′** = survey repeat `20261211T153038Z-r01-ceiling-survey` (corrected harness): the same grid plus dormant geometry per
  cell, a per-area dormant object inventory, dormant positive controls. Its structural results equal S cell for cell.
- **P** = points `20261211T065053Z-r01-ceiling-points`: 31 named points, 5 routes, synthetic controls, reload repeat,
  up/level/game stills. The labels were made from it.
- **P′** = points repeat `20261211T153359Z-r01-ceiling-points` (corrected harness): every physical reading of P reproduced
  exactly, plus dormant geometry per point, first-blocked column heights, navmesh offsets, dormant positive controls and
  fog-free game stills.
- **S″** = survey `20261211T224020Z-r01-ceiling-survey` and **P″** = points `20261211T224301Z-r01-ceiling-points`: the
  final harness (`85f739a`; harness `3fbaee48…`, byte-identical when built from `9ac4e15`). Both passed every required check.
  S″ records each cell's floor source and reproduces S′'s coverage counts; P″ reproduces every score of P and P′
  and is the first run with a full reload comparison (`final/`).

Data files named without a path are in [`docs/evidence/r01/`](../evidence/r01/) and are rebuilt by the scripts in
`tools/research/r01/` (§8), which refuse incomplete input. Raw run evidence stays local to the lab (`docs/VALIDATION.md`).

---

## 1 · Verdict

**Palace and caves first.** Neither has a ceiling that the running game uses: no active collider or rendered surface
lies over their rooms, and no game system reads a height for them. The scenes are cut-away sets for the top-down
camera. Looking straight up from the palace hall and side chamber, and from the broad cavern and the narrow tunnel,
nothing renders within 200 m (P stills `PA1/PA2/OS1/OS2-up`); at the palace doorway only the arch renders (4.7 m, PA3).
Top-down renders show every floor (S `r01-plan-*`).
The two differ in what Owlcat left behind, dormant:

- **Irovetti's palace** carries **disabled lighting-setup ceilings**: flat planes under `FakeObjects/Ceilings/…`
  (`Ceiling_Room3`, `Ceiling_Room4 (1)`, `Ceiling_Room7 (1–3)`, `Ceiling_Room8 (1)`, `OutdoorCeiling`, …), each an inactive
  object with a mesh collider and renderer. Their boxes lie over 89% of the sampled cells of the main palace part, 1.9–8.8 m
  above the floor (median 3.5 m) and varying by room (S′). Every palace point lies under one: PA2 3.65 m, PA3 and PA4 3.50–3.53 m, PA1 6.01 m,
  PA5 8.83 m (P′). They are **not** a reliable ceiling as they stand. One is named `OutdoorCeiling`. The plane over the
  PA3 doorway sits at 3.50 m, below the real arch at 4.7 m; either the plane does not match the architecture or its box
  overreaches from the next room. The palace cellar and chambers parts and the FW variant have none.
- **Old Sycamore's first level has no ceiling, active or dormant**: no active structural overhead in 1,742 cells and no
  lighting-setup surface. The only dormant surface above 0.5 m over its sampled cells is a flat water renderer
  (`Water/water3`) 9.75 m above five cells. Its second level has dormant `LIGHT_SETUP_DAY` renderers (no colliders)
  over 6% of cells at 6.6–8.9 m.

Across the 13 surveyed areas the same pattern holds. Dormant lighting-setup surfaces (`LightmapSetup/FakeObjects/Ceilings`,
`FakeObjectsAndBlockers/Ceiling`, `LightStatic/Ceiling`, `LIGHT_SETUP`) lie over:
- **all** sampled cells of the tavern: one flat quad per floor, 3.11–3.24 m above the room floors (3.21–3.24 m at every
  named point), just under the 3.4 m walls, but 0.78–2.33 m over six ground-floor stair cells and 4.72–5.13 m over five
  upper-floor stair cells;
- **all** sampled cells of Oleg's interiors (ground floor 2.7–3.3 m, a ceiling-named object that is not flat; upper floor
  a flat plane at 3.28 m over all 38 cells, each on a collider floor as S″ records, §3a) and of the Stag Lord
  hall interior (3.3–4.4 m, ceiling-named, not flat);
- **79%** of Vordakai level 2, with planes named after rooms (24 collider records across 12 room names, some rooms with
  planes at two heights) at 2.8–9.4 m;
- the throne room, as two large light-blocking cubes at ~7 m, renderer only.

There is no candidate over Vordakai level 1 (only fake-room walls and lamps, over 59 of its cells), SpiderCave's cave or
the palace's other parts. No object anywhere carries the game's
own `Ceiling` marker component (an empty `MonoBehaviour` in the firstpass assembly). No game code names these objects. They
are disabled before play, and their names say they serve the lightmap bake. They are evidence that Owlcat modelled room
heights for lighting in part of the sampled interiors: a flat plane over most of 5 of the 15 sampled indoor parts, and a
ceiling-named non-flat object over 2 more (7 of 15). They are not a height any system reads, and they are not
validated as a flight ceiling (§3a).

So a ceiling over an interior is still something Flight has to **define**. In some areas it can start from Owlcat's own
dormant planes, after an exact-surface check and review. In others, starting with the caves, nothing exists to start from.

- **What Owlcat authored** (Appendix A):
  - No ceiling height, upper surface or air volume that any system reads, in the assemblies or the 517 area blueprints.
  - An indoor/outdoor **lighting class** per area part (`BlueprintAreaPart.m_IndoorType`, or ≤1 light scene), read by
    post-processing, the local map and the weather switch, never as a height.
  - **Wall-top heights for line of sight** (`FogOfWarBlocker.HeightMinMax`).
  - A navmesh bake clearance (`RecastGraph.walkableHeight`) of 3 m in 12 of the 13 surveyed areas and 2 m in Vordakai
    level 1, a lower bound only.
  - One native flying ability (`FlyTest`, `AbilityCustomFly.MaxHeight` 15 m) with no cover test.
  - **Dormant lighting-setup surfaces** in part of the interiors, inactive at runtime (new in revision 2).
- **What Flight can reliably infer.** Inside Flight's band (0.5–9 m altitude, plus a ~1.9 m humanoid body), the active
  obstacles that do exist are detected by a **capsule overlap/sweep against collision**: arches and lintels (4.7–5.0 m),
  chandeliers (~7.5 m), posts (~3 m), rock overhangs (~6 m), eaves and tower platforms (4–6 m) and wall tops. It found
  **all 9 in-range obstructions** in the labelled set and misread **2 of the 22 clear points** (camera helpers), the best
  of the five methods. The original two probes each **miss 6 of the 9** (P and P′, `score.txt`, `score-rerun.txt`). The
  score is partly self-graded: the PA4 and TV3 labels lean on the capsule, giving 27/29 without them. A filtered version
  is unmeasured. It is the candidate to prototype, not a validated detector. Open sky is confirmed only at SL1 and SC2.
- **What still needs manual work.**
  - A vertical limit for every indoor and cave part. Lighting-setup planes, where present, give a candidate per room;
    elsewhere, wall tops or a template.
  - The exceptions where the game's class misleads: an `IndoorLikeEvening` palace part whose lighting planes include one
    named `OutdoorCeiling`, and SpiderCave mixing an outdoor clearing with a cave.
  - The rare helper collider that coincides with real geometry (`Black_Plane` in Vordakai level 2).
- **What remains uncertain.**
  - Whether the dormant planes cover the floors their boxes cover (exact-surface test).
  - Whether wall tops seed the rest.
  - Story-state variants, and stacked storeys (none found).
  - The re-basing hazard below, measured as ray geometry but not yet by flying a unit.

**Two hazards the current probe cannot see.**
1. *Upward rays miss real cover.* Collision and render meshes are mostly single-sided:
   - The Stag Lord hall roof is seen from above at 16.2 m, but not from below by either upward probe or by rendering (SL2).
   - A real rock overhang at 6 m in Vordakai 2 is missed by both upward probes at all 9 lateral positions (VT6).
   - A chandelier and a post are missed by the centre ray between their parts (TR2, TV4).
   - The synthetic single-sided quad reproduces this exactly (P `CTRL-synthetic`).
2. *The engine re-bases altitude on overhead surfaces.* `UnitEntityView.ForcePlaceAboveGround` finds the ground with
   the placement mask from 1 m above the unit's **current** position. Wherever a layer-0/8/21 surface lies between the
   floor and altitude + 1 m, that surface becomes the new reference floor, and the unit is placed altitude metres above
   *it*.
   - Measured candidates, at 6 of 31 points: chandelier top +7.65 m (TR2, from 7 m), arch tops +5.70 m (VT2, from 5 m),
     the Vordakai `Black_Plane` +6.04 m (VT6, from 7 m), eaves +7.0 m (SL3), tower platform +4.1/+7.6 m (SL5), wall ledge
     +3.48 m (PA4, from 3 m).
   - While the unit *moves*, `UnitMovementAgentBase.Move` casts the same mask from 2 m above the *shifted* raised
     position, then a 0.4 m sphere cast, so the band widens to altitude + 2 m along a route. At VT6 a 5 m flyer standing
     still keeps its floor, but moving it starts the cast at +7 m, above the plane at +6.04 m.
   - `ForcePlaceAboveGround` also retries from +5 m to +95 m when its first cast finds nothing.
   - Dormant surfaces are disabled, so they cannot re-base a flyer as long as the game keeps them disabled.
   - This is source inspection plus measured ray geometry for the standing case; it has not yet been observed on a flying
     unit.

## 2 · Area matrix

Planned vs tested: every target loaded through the game's own transition (`Game.LoadArea`, no autosave) from the DATA
prologue fixture, paused for measurement; scenes confirmed loaded (S/P `scenes`, `localMapAreas`). "Dormant" means a
disabled collider or renderer, or one on an inactive object (§3a); boxes are conservative, so "over" a point means under
the object's world box. Direct-load limits:
story-gated dynamic scenes may differ from a real playthrough (doors, props, NPCs); static geometry (walls, arches,
roofs) is in the static scenes and loads unconditionally. Arrival: in P every area reached ordinary play (`Default`, no
dialog) before the harness paused it; S kept no per-area load record, but each surveyed area's grid and plan stills
show its scenes present.

| Target | Tested (points) | Planned rooms covered | Usable metadata | Geometry reliability | Counterexamples | Confidence | Proposed fallback |
|---|---|---|---|---|---|---|---|
| **Irovetti's palace** (`IrovettiPalace`, part `IrovettiPalace` IndoorLikeEvening) | PA1 central fountain hall (first labelled a colonnaded courtyard from the level still; the fog-free game still shows a walled hall, roofing not determinable from the cut-away), PA2 side chamber, PA3 doorway under arch, PA4/PA5 either side; route R-PA | throne room **not identified** (labelled "hall" from the plan; the still shows a courtyard). Side chamber, doorway: yes | Indoor class (yes, but its lighting planes include one named `OutdoorCeiling`); LOS wall tops 5.8–7.7 m; **dormant lighting-setup ceilings** over every point (3.50–8.83 m) and 89% of the main part's cells (box), none in the cellar/chambers parts | No active ceiling (S: 2.9% of 1,137 cells have active structural overhead ≤12 m, all arches); arches found by column/render, centre rays miss at PA3 | PA3 centre miss; PA4 re-base +3.48 (PA4 is 1.1 m off the navmesh, against a wall); R-PA at 5 m: ends clear, first contact a wall column beside the arch, then the arch | High that no active ceiling exists; low that the dormant planes are usable as they stand (PA3 plane 3.50 m below the 4.7 m arch); medium on room identity | Per-room limit seeded from the dormant planes after an exact-surface check; live capsule check for arches |
| **Old Sycamore caves** (`OldSycamoreDungeon_FirstLevel`, IndoorLikeNight) | OS1 broad cavern, OS2 narrow passage, OS3 ramp (15.3→18.2 m floor), OS4 under camera helper | all three planned kinds | Indoor class; LOS cave-wall tops 5–12 m; **no dormant lighting-setup surface** on level 1 (the only dormant surface over its cells is a water renderer 9.75 m above five cells); level 2: `LIGHT_SETUP_DAY` renderers over 6% at 6.6–8.9 m | No cave roof, active or dormant, on level 1 (S: 0 structural overhead in 1,742 cells); level 2: 2 structural + 3 critter hits in 1,403 | Probe B reads 0.4–2.0 m on `CameraBlock (6)` (layer 4) at OS4 — a pure camera helper; OS3 down sweep/column fooled by `CameraBlock (5)` | High | Per-part limit; filter layer 4 |
| **Vordakai's tomb** (L1 `VordakaiTombLevel1`, L2) | VT1 main chamber, VT2 corridor under arch, VT3/VT4 beside, VT5 stairs, VT6 L2 overhang; route R-VT | main chamber, corridor, stairs (no overlapping floor exists) | Indoor class; LOS tops 6–12 m; L1: no dormant ceiling; **L2: dormant `LightmapSetup/FakeObjects/Ceilings/Room*` planes named after rooms** over 79% of cells at 2.8–9.4 m (VT6 under `RoomNine` at 6.18 m, beside the real 6.0–6.2 m overhang) | Rooms open above; arch 5.01 m consistent (6/8 offsets); real overhang in L2 missed by upward probes | VT1 render-up 1.3 m from a visual-only glow; VT6 missed by A/B; `Black_Plane` (layer 0, in the placement mask) both coincides with real rock and would re-base a flyer | High (L1), medium (L2 caves) | Per-part limit + live capsule; helper list must not be name-based |
| **Stag Lord's fort** (`StagLordFort`, outdoor; `StagLordFort_Indoor`) | SL1 open courtyard, SL2 under hall roof, SL3 eaves, SL4 outside eaves, SL5 under watch tower; route R-SL | courtyard, covered structure, boundary | Outdoor part has real roofs; the hall's interior is a separate indoor part (90 cells, no active overhead; a dormant `LightStatic/Ceiling` renderer, layer 8, over all 90 at 3.3–4.4 m) | Roof single-sided: seen from above only (down sweep 15.5–16.7 m at 8/8 offsets; upward probes 1/9; render-up 0) | SL2 missed by every upward method; eaves slope 3.9–7.5 m across 2 m | High | Outdoor = sky + live capsule (catches single-sided roofs) |
| **Ordinary tavern** (`CapitalTavern_Indoor`) | TV1 common room, TV2 back room, TV3 doorway (estimated, lands beside the wall), TV4 post with braces, TV5/TV6 doorway sides; route R-TV | common room, smaller room, beam/post; doorway approximate | Indoor class; LOS wall tops **3.4 m**; **dormant `FakeObjectsAndBlockers/Ceiling/Quad`**, one flat quad per floor, over every sampled cell: 3.21–3.24 m above every named point (TV1–TV6, all on the ground floor); full survey ranges 0.78–3.24 m on the ground floor (3.11–3.24 m over its 159 room-floor cells, lower over 6 stair cells) and 3.13–5.13 m on the upper floor, which has no named point (3.13–3.21 m over 138 cells, 4.72–5.13 m over 5 stair cells) | No active ceiling; walls 3.4 m tall; upper floor is a separate region | R-TV: blocked at 3 m altitude by the wall top, clear from 5 m — a flyer passes **over** the wall into the next room | High | Per-part limit seeded from the dormant quad (3.24 m), consistent with the walls |
| Jamandi throne room (fixture area, substitute control) | TR1 aisle, TR2 chandelier, TR3 nave; route R-TR; reload repeat | — | Indoor class; **no LOS blockers within 12 m** of samples; two dormant `LIGHT_SETUP` cubes (renderer only) over 98% of cells at ~7 m | No active ceiling; ridge beam 16.4 m; chandeliers 7.5 m | TR2: centre rays thread the chandelier; re-base onto it from 7 m | High | Per-part limit (no wall-top seed; the light cubes are not a surface to trust) |
| SpiderCave (Sprint 1 area `b10e8651…`) | SC1 cave part, SC2 outdoor clearing at the S1 surface Y 0.275 | — | Area mixes outdoor (`SpiderCave`, 4 light scenes) and indoor (`SpiderCaveIndoor`) parts | Cave part: no active structural overhead in 489 cells (one column clear to 2 m, first blocked at 3 m by roots); no dormant surface | — | High | Per-part limit (nothing to seed from) |

**Sprint 1 `- / -` revisited.** Run `20261128T055509Z` measured one XZ position three times (before, raised, restored:
same surface 0.275); it is not three locations. Its committed still (`docs/evidence/s01a/…-02-elevated.jpg`) shows an
open grassy clearing under the sky. Its surface Y 0.275 matches the collider floor of 24 survey cells within ±0.03 m
(36 within ±0.05 m, inclusive, on millimetre values), every one in SpiderCave's *outdoor* part and none in its cave part (S; matched on the collider floor
`floorY`, not the navmesh `navY`, which matches 10 cells within ±0.03 m, also all outdoor). So the reading was open sky, not evidence that a cave lacks a roof. SC2 is a nearby reproduction (same area,
placed at navmesh height 0.275, collider floor measured 0.296; exact XZ unrecoverable: the DESKTOP raw evidence is not on DATA) and reads null/null again. The
SpiderCave area does not overlap another sample.

**Historical probes on DATA.** 633 earlier result files carry NativeProbe readings: ThornRiverCamp and the tutorial
encounter always null; the throne room null except the ridge beam (16.40 m). Consistent with P.

## 3 · Validation detail

**Instrument controls (P `CTRL-synthetic`, open courtyard SL1).** Box (renderer + box collider) 3 × 0.2 × 3 m with
underside 5.00 m: A 5.00, B 5.00, down sweep top 5.20, render-up 5.00, column clear to 4 m and first blocked at 5 m. Single-sided quad facing up
at 7.00 m: A null, B null, render-up null (all three miss, as expected for back faces), down sweep 7.00, render-down
7.00, column clear through 7 m (first blocked test 8 m). Render of the floor from 2 m: 1.994 m. After removal all probes null again. Global physics
settings untouched (`queriesHitBackfaces` false, `queriesHitTriggers` true, recorded).

**The two existing probes compared.** A = placement mask 2097409 (layers 0 Default, 8 Ground, 21 GroundNoCamera),
*including* triggers (global setting true), not skipping units. B = all layers, triggers ignored, skipping colliders
under a `UnitEntityView`. Differences seen: B hits layer-4 camera helpers (`CameraBlock`, `Cube`), layer-14 trees and
rocks and ambient critters (`CritterCentipede`, layer 9 — not a `UnitEntityView`); A misses all of those and also any
real cover on other layers. Neither sees a surface from its back face. Survey (S): B structural hits 158 / 15,498 cells,
B helper hits 100, B critter hits 4, structural cover seen only from above 246, helper seen only from above 124
(`survey-classes.txt`; one helper/critter definition for every table, `r01common.py`).

**Per-method score on the 31 labelled points (P, `score.txt`).** Labels: presence of overhead from the up/level stills
(independent); heights from cross-method agreement (so height agreement is not fully independent for render-up and
column, and the PA4/TV3 labels lean on the column). The column is scored with a wider window (first blocked height
−1.3/+1.0 m of the label) because it steps in whole metres; rays use ±0.6 m. The downward sweep uses `RaycastAll`,
which returns one hit per collider, so it reports the top face of the first collider from above and hides that
collider's lower surfaces (SL5 reports the tower roof at +7.6 m, not the platform at +4.1 m). Denominators: **9 in-range
obstructions** (labels ≤ 12 m: TR2, PA3, PA4, VT2, VT6, SL3, SL5, TV3, TV4) and **22 points clear within the band**
(TR1 and SL2 have structure above 12 m only). The capsule is scored by its *first blocked* height (one metre above its
last clear height; 2 m when no tested height is clear).

| Method | Correct (of 31) | Missed (of 9 in-range) | Misleading (of 22 clear) | Wrong height |
|---|---|---|---|---|
| A (original, placement mask) | 25 | 6 (TR2, PA3, PA4, VT6, TV3, TV4) | 0 | 0 |
| B (original, all layers) | 24 | 6 (same) | 1 (OS4 camera helper) | 0 |
| Downward sweep | 23 | 3 | 2 (camera helpers) | 3 (reports tops, not undersides) |
| Render up (4° cone) | 28 | 1 (TV3 wall edge) | 2 (VT1 glow, VT4 sconce) | 0 |
| Capsule column (r 0.4 m, floor+0.3 → 12 m), first blocked height | 29 (27/29 excluding PA4, TV3) | 0 | 2 (camera helpers) | 0 |

Above Flight's band: TR1 beam 16.4 m and SL2 roof 16.2 m (both "verified clear through 12 m"; the SL2 roof is missed by
every upward method). A miss is reported only as "no qualifying hit"; open sky is claimed only for SL1 and SC2.

**Floors.** Every height in this report is measured from the *collider floor* (the placement-mask surface found by a
downward ray from 2 m above the point), except at 6 survey cells in Old Sycamore L1 that S″ records as navmesh fallbacks
(§3a, floor source); every named point's floor is the collider's. At the 31 points the collider floor and the height of
the *nearest navmesh position* agree within 0.031 m (SL3), but that comparison is made beside the point where the point is off
the navmesh: PA4 is 1.10 m from the nearest navmesh position (against a wall), TV3 0.25 m, TV2 0.19 m, SL3 0.17 m. The
first run's `floorAmbiguous` flag ignored that horizontal offset; the corrected harness records `offNavmesh` and
`floorMinusNavY` per point. In the survey grid, `navY` is the height of a navmesh node (either graph) and differs from
the collider floor by more than 0.3 m in 8,111 of 15,498 cells (millimetre values), almost always with the node *above* the collider (down
to −2.1 m floor−node; `survey-summary.json` `floorVsNav`). The survey's heights use the collider floor except at
the 6 recorded navmesh fallbacks (§3a, floor source). Every named point's floor is the collider's (`floorSource` `mask`
at all 31 points in P″). No
point started inside a collider. Dormant (inactive or disabled) geometry: §3a.

**Lateral offsets (±0.5, ±1 m; probe B at 8 offsets).** Of the 9 in-range obstructions, the centre rays miss 6 (TR2, PA3,
PA4, VT6, TV3, TV4). Five of those six are hit by at least one offset ray within 1 m (TR2 1/8, PA3 2/8, PA4 1/8, TV3 1/8,
TV4 2/8); VT6 is missed at all 9 positions (single-sided). The three the centre ray finds are hit at most offsets (VT2
6/8, one at 4.39 m; SL3 6/8, 3.9–7.5 m; SL5 8/8). TR1's beam above the band is hit at 6/8. A centre ray cannot certify a
body.

**Routes (capsule r 0.4 m, body 1.8 m, swept in a straight line A→B at 3/5/7/9 m; not a navmesh path, and the floor
along R-PA's line rises to 2.2 m, so these are geometry probes, not executable routes; Flight's medium humanoid has
corpulence 0.5 m).** R-PA (through the palace arch): ends clear at 5 m; first contact at 37% is a wall column beside the
arch (`palace_wall_column_02`), then the arch. R-VT (Vordakai corridor arch): blocked mid-route at 3 and 5 m, clear at 7 and 9 m.
R-SL (outside eaves → roofed floor): blocked by the hall structure at every altitude. R-TV (tavern doorway): blocked at
3 m by the 3.4 m wall top, clear at 5–9 m, i.e. over the wall. R-TR: clear. Both endpoints clear, middle obstructed:
R-PA and R-VT.

**Reload repeat and run repeat.** After leaving for the tavern and reloading the throne room, TR1 (16.397, 16.397, down
19.003, render 17.806) and TR3 (all null) reproduced exactly in P and in P′. P′ also repeats the whole of P: every floor,
both rays, the downward sweep, the capsule, render-up, all 8 offsets per point and all 5 routes are identical, and the
per-method score is identical (`score-rerun.txt`). S′ repeats S: identical structural counts in every area; only cells
involving ambient critters (which move) differ (`survey-rerun/`). P′'s own harness verdict failed two checks (§6): the
repeat check compared all dormant objects, and unit-attached ones follow the units (TR1: 37 vs 25, every difference a
party selection volume or an NPC's cloth collider; scene geometry identical); and two game stills are dark (VT6 looks
at `Black_Plane`, OS2 is a dark cave at 0.234 visible). The repeat check now compares the scene dormant objects one by
one (path, kind, world box), not their count (`a7ec3e4`, box added afterwards), and from revision 3 the harness holds each reload measurement to the same completeness
checks as every point and compares the scene signature as a multiset, duplicates included; `validate_points.py` does the
same and must agree with the harness's verdict. P and P′ predate the signature, so their reload comparison is labelled
**reduced**: P has no dormant record; P′ compares scene objects by path hints, as a set without multiplicity
(`points-validation*.txt`). The final run P″ is the first full capture: both reload points are complete, repeat every
reading, and match their scene signatures as multisets, and the script's verdict agrees with the harness's passed
"reload repeat reproduced" (`final/points-validation.txt`). P″ also repeats P′'s per-method score exactly
(`final/score.txt`); its samples differ from P′'s only where units move (an ambient centipede under one OS3 offset ray,
and the number of in-band dormant objects at OS4, which counts unit-attached volumes).

### 3a · Dormant geometry

**The first run's check was invalid.** The first points run listed "inactive colliders above" each point from
`Collider.bounds`. Unity returns empty bounds for a disabled collider or one on an inactive object. The corrected
harness confirms this for **every** dormant collider in every surveyed area (S′ census, e.g. throne room 615/615, palace
2,613/2,613). So that check could find nothing, and its "none above any point" result is withdrawn.

**Valid measurement.** Each dormant collider's world box is computed from its own shape through its transform:
box centre and size, sphere radius, capsule radius, height and axis, or the mesh collider's mesh bounds. Each dormant
mesh or skinned renderer's box comes from its mesh bounds. The boxes are conservative. Effects renderers (particles,
lines, sprites), a few mesh-less renderers and mesh colliders, and two character controllers are not measured. They are
counted per area in `dormant-objects.txt`, so absence is claimed only for the measured kinds.
- **Positive controls**, in both S′ (fixture area) and P′ (SL1): an inactive box at 5.0–5.2 m, an active box with
  collider and renderer disabled at 6.0–6.2 m, and an inactive up-facing quad at 7.0 m.
- All three colliders were found in the column at their designed heights within 0.05 m, and all three renderers were
  found. Those runs did not assert renderer heights; the harness does from `a7ec3e4`, and S″ and P″ passed that check.
  The offline validators check the collider heights in detail.
- The active probes read the same before and with them (they stayed dormant), and the engine's own `Collider.bounds`
  was empty for all three. All were removed afterwards.

**What the measurement found** (S′, `dormant-objects.txt`; per point in `samples.csv`, P′):
- Most dormant objects over the grid are not structure: unit selection and spell-range volumes (layer 16), cloth and
  ragdoll colliders, creatures' skinned meshes (whose boxes span whole areas), the rain decal volume over every outdoor
  cell, camera helpers, interactive objects.
- The rest includes a set of **flat lighting-setup surfaces** under `FakeObjects/Ceilings`, `FakeObjectsAndBlockers/Ceiling`,
  `LightmapSetup/FakeObjects/Ceilings`, `LightStatic/Ceiling` and `LIGHT_SETUP`, mostly a mesh collider and renderer pair on
  layer 0 or 8.
- No game code refers to these names (decompile searched), no object carries the game's `Ceiling` marker component, and
  they are disabled when play starts. Their use is inferred from their names: occluders for the lightmap bake.

**Reconciled with the grid.** Before anything is counted, each area's dormant file must name its area and cell count and
reproduce the survey grid's own per-cell count of dormant objects (`dormantInBand`) cell by cell, object by object and in
total: 35,631 cell intersections in 15,498 cells, all reconciled in S′. An object missing from the file, a count moved
between objects or a file for another area is refused (`analysis-selftest.txt`), so missing evidence cannot shrink the
coverage.

Sampled cells under a lighting-setup box, underside 0.5–12 m above the floor, counted when the box comes within 0.4 m of
the sample (`dormant-coverage.txt`, which also gives sample-centre containment). Three measures, from narrow to broad:
under a **flat plane**; under a **flat or ceiling-named** candidate; under **any lighting-setup object's box**. The broad
measure includes the throne room's two light cubes (407 cells), Old Sycamore L2's `LIGHT_SETUP_DAY` renderers (87) and
Vordakai L1's fake-room walls and lamps (59), which are not ceilings:

| Area · part | Cells | Under a box | Underside above floor (min / median / max) |
|---|---|---|---|
| Throne room | 415 | 98.1% any (two `LIGHT_SETUP` cubes, renderer only); 0% flat | 6.93 / 7.12 / 7.83 (cubes) |
| Tavern, ground floor | 165 | 100% flat (`…/Ceiling/Quad`) | 0.78 / 3.24 / 3.24 (room floors 3.11–3.24; 6 stair cells 0.78–2.33) |
| Tavern, upper floor | 143 | 100% flat (its own quad) | 3.13 / 3.20 / 5.13 (138 cells 3.13–3.21; 5 stair cells 4.72–5.13) |
| Palace, main part | 929 | 89.0% flat (`FakeObjects/Ceilings/*`) | 1.92 / 3.53 / 8.83 |
| Palace cellar, chambers; palace FW | 159, 49; 814 | 0% | — |
| Old Sycamore L1 / L2 | 1,742 / 1,403 | 0% / 6.2% any (renderers, not flat) | — / 8.50 median |
| Oleg's ground floor | 42 | 100% ceiling-named, not flat (`LightStatic/Ceiling (1)`) | 2.68 / 3.26 / 3.29 |
| Oleg's upper floor | 38 | 100% flat | 3.28 / 3.28 / 3.28 over all 38 cells (S″, every floor recorded as the collider's); S′ could not tell 32 of them from navmesh fallbacks and excluded them, giving 3.28 over 6 |
| Stag Lord indoor | 90 | 100% ceiling-named, not flat (`LightStatic/Ceiling`, renderer only) | 3.29 / 3.43 / 4.36 |
| Vordakai L1 | 1,513 | 3.9% any (fake-room walls and lamps, not ceilings) | — |
| Vordakai L2 | 1,813 | 79.0% flat (planes named after rooms) | 2.79 / 6.04 / 9.37 |
| SpiderCave cave | 489 | 0% | — |
| All indoor cells (15 parts) | 9,804 | **26.6% under a flat plane** (2,606); 27.9% under a flat or ceiling-named candidate (2,738); 33.6% under any lighting-setup object's box (3,291 within 0.4 m; 3,232 with the sample centre inside) | |

**By part:** 5 of the 15 sampled indoor parts have a flat candidate over at least half their cells (tavern ×2, palace
main, Oleg's upper floor, Vordakai L2); 7 of 15 counting the ceiling-named non-flat objects over Oleg's ground floor and
the Stag Lord interior. The other 8 have none over most of their cells: the throne room (light cubes only), palace
cellar, chambers and FW, Old Sycamore L1 and L2, SpiderCave's cave and Vordakai L1.

**Floor source.** A survey height is measured from the floor that the placement-mask ray finds below the navmesh node;
where that ray finds nothing, the harness used the navmesh height instead. The final harness records which, per cell
(`floorSource`) and per point. **S″: 6 of the 15,498 cells are navmesh fallbacks, all in Old Sycamore L1, none under any
lighting-setup box**; their heights are relative to the navmesh, not to a floor collider, so the survey tables count them
separately (`final/survey-rates.txt`, `final/survey-validation.txt`) and the dormant heights exclude them. Every other
cell, and every named point (P″), stands on the collider floor. S and S′ did not record the source; a fallback always
stores the floor equal to `navY`, so their tables treat the 38 such cells (those 6 and 32 on Oleg's upper floor) as
possible fallbacks and exclude them. S″ shows the 32 on Oleg's upper floor to be collider floors that coincide with the
navmesh; including them leaves that floor's height at 3.28 m.

**How far to trust them.** In favour:
- They are flat planes in Vordakai level 2, the palace, the tavern and Oleg's upper floor, named after rooms.
- The tavern's quad (3.24 m) sits just under its 3.4 m walls, and Oleg's at ~3.3 m.
- At VT6 the Vordakai plane (6.18 m) coincides with the real overhang (6.0–6.2 m).

Against:
- The palace plane over the PA3 doorway (3.50 m) lies below the visible arch (4.7 m).
- A palace plane is named `OutdoorCeiling`.
- The throne room has only two light-blocking cubes.
- Box coverage overstates mesh coverage wherever a plane is not rectangular or is rotated.

These are candidates: none is a validated ceiling until the plane itself is tested at the point (§5 follow-up). Dormant
objects also change with story state, which this direct-load setup does not vary.

**Raw headroom vs legal altitude.** Flight's legal range is 0.5–9 m of mechanical altitude above the reference surface
(`Main.Limits`), takeoff 3 m, step 1 m. A grounded medium humanoid's rendered bounds reach ~1.85 m (run
`20261204T141127Z`); radius 0.5 m (corpulence). So a 9 m hover needs ~10.9 m of free column, and a route needs the swept
capsule, not the centre ray. Hover pose offsets are cosmetic and excluded. The floor under a moving flyer changes along
a route (ramps OS3, stairs VT5), and the engine's re-basing (§1) can change it without the floor changing. No gameplay
limit is chosen here.

## 4 · Coverage and effort

**Denominators.**
- Sampled points: 31 (+2 reload repeats, 1 control set, 5 routes) in 8 areas (7 targets' areas plus the fixture's
  throne room); about 21 distinct rooms or spaces (several points share a room, e.g. both sides of one doorway).
- Survey cells: 15,498 in 13 areas (20 local-map parts, 15 of them indoor; S, all areas present, totals cross-checked in
  `survey-validation.txt`). Interior/cave cells with *active* structural overhead within 12 m: 0–6.5% per area (throne
  room 6.5%, palace 2.9%, Vordakai ≤1%, caves ≤0.1%, tavern 0.3%). Exceptions to "no ray hit within 60 m" elsewhere: 27
  throne-room cells hit the truss beam above 12 m; one SpiderCaveIndoor cell's column is clear to 2 m and first blocked
  at 3 m by roots (`big_roots_03`, layer 14); ambient critters are counted separately (4 cells in S). Flat dormant planes lie
  over 26.6% of the 9,804 indoor cells, any lighting-setup object's box over 33.6% (§3a; S″ the same). 6 cells' floors,
  all in Old Sycamore L1, are navmesh fallbacks (S″, §3a). The grid keeps one walkable node per 2–4 m × 1.5 m bin, so these are sampled-location claims
  under the loaded story state.
- Inventory (all, not physically validated): 517 area blueprints, 510 enterable; 620 part references in enterable
  areas: 371 indoor references (296 explicit `IndoorType`, 75 implied by one light scene) = **352 distinct indoor part
  GUIDs over 267 named indoor static scenes** (9 references name no static scene); 249 outdoor references (247 parts)
  over 95 static scenes. 9 test-like areas and ~20 FW/variant areas are included in those counts.

**Decisions on the sample.** Best automatic method (capsule column): 29/31 raw, 27/29 on the points whose labels do
not lean on it; a layer-filtered version is expected to remove the 2 camera-helper errors but was not measured.
Misleading hits: 2 of 22 clear points (camera helpers). Missed known cover by the original probes: 6 of 9 in-range
obstructions. Unknown: the vertical limit of every interior point (25 of 31 points lie in indoor-classified parts; none
has an active ceiling to measure; 15 of the 25 lie under some lighting-setup object's box: 12 under a flat or
ceiling-named candidate, PA1–PA5, TV1–TV6 and VT6, and TR1–TR3 under the throne room's light cubes only).

**Authoring job (bounded, not extrapolated).**
- *Templates:* 2–3 suffice for the sample: an open-top room set (palace, tomb, tavern, throne room), an open-top cave
  (Old Sycamore, SpiderCave, Vordakai L2) and outdoor (sky plus live checks).
- *Per-part limits:* one vertical limit per indoor configuration key, at most **352** part GUIDs or **267** named static
  scenes depending on the key (shared scenes and the 9 blank references need a decision). Seeds, in order:
  1. **Dormant lighting-setup planes** where they exist. In the sample a flat plane covers most of 5 of the 15 indoor
     parts (tavern ×2, palace main, Oleg's upper floor, Vordakai L2), and a ceiling-named non-flat object 2 more (Oleg's
     ground floor, Stag Lord indoor): 7 of 15. They can be harvested automatically in
     the same survey pass, but each needs an exact-surface check and a look at the room (PA3's plane is below its arch).
  2. **LOS wall tops**, as candidates only. The harness picked blockers by bounding circle, and its set includes a top
     2.0 m below OS2's floor and one 21.8 m above OS3's.
  3. A template default.

  The survey measured 13 areas in about 3 minutes of game time, so an automated pass over all 510 areas is a few lab
  slots. Human review with plan stills is assumed at ~1–2 min per scene (≈4–9 h). Where a plane exists, the review
  confirms it rather than invents a number.
- *Local exceptions:* none needed in the sample if live capsule checks run (all 9 in-range obstructions detected).
  Helper colliders need a layer/collider filter; colliders like `Black_Plane` that are both helper-named and real need a
  per-scene override (1 in 8 sampled areas).
- *Bespoke mapping:* classification exceptions, 2 found in 8 areas: a palace part whose lighting planes include one
  named `OutdoorCeiling`, and SpiderCave's mixed parts.
- Assumption labels: the plane coverage (5 of 15 indoor parts flat, 7 of 15 with the ceiling-named objects; 26.6% of
  indoor cells under a flat plane, 33.6% under any lighting object; box-based), the per-scene review time and
  the exception rate are sample rates, not inventory-backed extrapolations.

## 5 · Recommendation

| Option | Verdict |
|---|---|
| Direct metadata | Not available: no height that any system reads. The indoor class is a useful regime switch only. Dormant lighting-setup planes are authored geometry but not metadata: disabled, unvalidated, with no flat plane over most of 10 of the 15 sampled indoor parts and no flat or ceiling-named candidate over most of 8. |
| Live collision queries alone | Rejected as an authority for interiors: they declare open-top rooms "clear to 60 m" (no active ceiling exists), and upward rays miss single-sided cover (SL2, VT6). A capsule overlap/sweep is the best candidate for *local obstacles* inside the band (29/31 raw, partly self-graded; filtered accuracy not yet measured). |
| Offline derivation | Useful as the seed: the dormant lighting-setup planes per room where they exist, wall-top heights elsewhere, and a helper/overhead census per scene; cannot supply a ceiling where none was modelled (Old Sycamore L1, SpiderCave's cave, Vordakai L1). |
| Authored defaults with exceptions | Needed for every indoor/cave part; cheap per part. |
| **Hybrid (recommended)** | (1) Regime from the game's own class: outdoor parts use the sky; indoor parts use a per-part **authored vertical limit**, seeded offline from the dormant lighting-setup planes where they exist (after an exact-surface check) and from LOS wall tops elsewhere, then reviewed; a part without a reviewed value is *unknown* and keeps flight at its conservative default (the charter: missing data is not evidence of flyability). (2) Live **capsule overlap at the target height and capsule sweep along the executed route**, with the creature's own radius and height, excluding camera/helper layers (4, 22, 18) and units/critters, for arches, lintels, chandeliers, posts and roofs (single-sided included) — to be prototyped and validated on held-out labelled points with every overlap retained. (3) A **re-basing guard** that reproduces the engine's own geometry: `Move`'s cast from 2 m above each shifted position plus its 0.4 m sphere cast, and `ForcePlaceAboveGround`'s cast from 1 m above (with its +5…+95 m retries); any placement-mask surface it finds between the floor and that height refuses or restricts the order. |

**Preview and execution share one decision.** A single pure function in `Core` (`AirspaceDecision(regimeLimit,
columnClearTo, sweepFirstHit, rebaseSurface, creatureHeight, radius) → allowed max altitude / refusal reason`), fed by
one native adapter that takes the measurements. The aim preview calls it for its quote and label; the click re-runs the
same measurements and the same function before committing, exactly as the route re-check at the click does today, and
refuses on any change.

**Next experiments (pass conditions).** First, because it decides how much of the authoring can be seeded: test the
dormant planes as surfaces. For each lighting-setup object over a sampled point, build a temporary mesh collider
from its mesh (the collider's mesh, or the renderer's for renderer-only candidates such as Stag Lord's `LightStatic/Ceiling`)
on an otherwise unused layer. Cast a ray **up from the point and down from above** against that layer only, so that
single-sided triangles facing either way are met, record the hit height, then remove the copy. Run this at PA1–PA5,
TV1–TV6, VT6 and the Stag Lord indoor floor.
- Positive controls: an inactive up-facing quad of known height (the upward ray misses it, the downward ray must hit it)
  and a down-facing one.
- Negative control: Old Sycamore L1, where no candidate exists.
- *Pass:* the mesh itself is hit at the point, by either ray, within the object's box height range. The hit height (not
  the box minimum) is the candidate limit. A box with no mesh hit counts as a miss.
- The palace planes are then reviewed against the visible architecture (PA3).

Second, before any indoor flight. Confirm the re-basing hazard natively, Flight + harness only, recording
the flyer's Y and the collider its placement selects: at TR2 (chandelier, fixture area) take off and hold at 9 m; at
VT6 (Vordakai L2 plane) hold at 5 m, then move 2 m horizontally under the plane; at SL1 (open sky) the same 9 m hold and
2 m move as control. *Pass (hazard absent):* entity Y − true floor equals the requested altitude ±0.05 m throughout, at
all three. *Fail (hazard present):* TR2 or VT6 shows the unit re-based onto the measured surface (+7.65 / +6.04) while
the control passes — the guard in (3) is then mandatory before any indoor flight.

## 6 · Audit

**Revision 2 changes** (owner review of PR #18):
1. *Obstruction statistics.* The labels hold 9 in-range obstructions and 22 clear points, not 10 and 21. Both original
   rays miss 6 of 9. The score table, offsets paragraph, §1, §4 and the PR description now use these denominators, and
   `score.py` prints them.
2. *Dormant geometry.* `CeilingResearch.cs:472` (revision 1) used `Collider.bounds`, which is empty for every dormant
   collider (confirmed in all 13 areas), so its "none above any point" is withdrawn. It is replaced by shape-based boxes
   with positive controls (§3a). The new measurement found dormant lighting-setup ceilings in part of the sampled
   interiors (revision 2 said "about half"; revision 3 counts 5 of 15 indoor parts with flat planes, 7 of 15 with the
   ceiling-named objects). The categorical "no ceiling in the game's data" is narrowed to "no ceiling that the running game uses";
   Q1's answer now includes them.
3. *Survey tables.* `survey-summary.json` (revision 1) was built from 12 of the 13 survey files and lacked
   VordakaiTombLevel2's 1,813 cells (13,685 of 15,498). All three survey tables are now rebuilt from the complete run S by one script,
   `survey_tables.py`, which also reproduces `survey-rates.txt` and `survey-classes.txt` (one helper/critter definition).
   It refuses a run with a missing, unsampled or truncated area, and cross-checks the totals (15,498 in every file,
   `survey-validation.txt`). Separating critters changes three counts: Old Sycamore L2 structural 5 → 2 (+3 critter),
   Vordakai L2 18 → 17 (+1), B structural 162 → 158 (+4).
4. *Fail-safe tools.*
   - The harness now fails named required checks when any of these is missing: a planned area, point or route; the
     instrument or dormant controls at their designed readings; the reload repeat match (scene geometry); a render
     probe (any error); a requested still (it waits for the asynchronous write); or a game still with the scene
     visible.
   - Manifests (`r01-survey-manifest.json`, `r01-points-manifest.json`) are rewritten after each area, so an interrupted
     run leaves an accurate partial record. Revision-2 commits before `9deb05e` froze an empty copy of the area list
     (a Json.NET copy-on-reparent behaviour); the analysis reads the runtime result instead.
   - `validate_points.py` applies the same rules to any points run, old or new: every reading key, both render probes,
     8 offsets, 5 placement altitudes, 4 route sweeps, every planned area record, both reload transitions, and the
     dormant and capsule controls at their designed values. `make_samples.py` and `score.py` refuse to run on a run or
     label set that fails it.
   - `survey_tables.py` and `dormant_tables.py` judge a run against an independent expectation (the fixture's area plus
     the inventory's survey targets), and the latter checks the dormant controls in detail.
   - `selftest.py` damages real runs 13 ways and requires each script to refuse them deliberately (its `FAILED:` report;
     a crash does not count), with 3 unmodified baselines that must pass: 16/16 (`analysis-selftest.txt`). The damage
     cases include points reduced to ids, missing render readings, faked controls, missing area records, failed reloads,
     an area removed from the record, files and inventory, and emptied grids with their counts kept.
   - Survey runs with a manifest are checked against both the inventory and the manifest. The first survey, S, predates
     manifests and is checked against its inventory alone.
   - The survey grid records truncation (`bins` > 4,000 fails).
5. *Remaining discrepancies.*
   - The capsule column is reported as last clear and first blocked height everywhere, and scored by the first blocked.
     The revision-1 labels said "blocked at 7 m" where the column was clear to 7 m and blocked at 8 m (TR2; also PA3,
     VT2, TV3, TV4, OS3 wording).
   - Floors are the collider floor, with the navmesh comparison stated as made beside the point (PA4 1.10 m off the
     navmesh).
   - The survey `navY` is a node height that differs from the floor in 8,111 cells.
   - The Sprint 1 match criterion is stated (collider floor ±0.03 m).
   - The black game stills are withdrawn and replaced, and the darkness is measured.

**Revision 3 changes** (independent review of `8ffc21f`, which accepted the research direction):
1. *Dormant evidence reconciled.* `dormant_tables.py` checks each dormant file's area and cell count and its census, and
   reconciles the listed objects with the grid's `dormantInBand` column in total, per cell and per object; any gap is a
   refusal. The harness writes the totals into the file (`cellIntersections`, `objectsListed`) and the area record
   (`gridDormantIntersections`).
2. *Reload validation.* The harness (`MeasurementProblems`) and `validate_points.py` hold the reload measurement to the
   same completeness checks as every point and compare the scene signature as a multiset. The script states the comparison
   capability (full, or reduced for legacy captures, as for P and P′) and, for a full capture, must agree with the
   harness's verdict.
3. *Denominators and classes.* 15 indoor parts (not 16); 5 with a flat candidate over most of their cells, 7 with the
   ceiling-named non-flat ones; 26.6% flat-plane against 33.6% any-object coverage; tavern ranges per floor with the named
   points' 3.21–3.24 m in context; 20 local-map parts (not "16 area-part groups"); the Appendix A12 range.
4. *Floor source.* Grid column `floorSource` and point field `floorSource` (`mask`, `nav`, `planned`); legacy runs report
   possible fallbacks (floor equal to `navY`: 38 cells, 32 of them on Oleg's upper floor), counted separately and excluded
   from the dormant heights. The final survey S″ records 6 fallbacks, all in Old Sycamore L1 and under no candidate; the
   32 Oleg's cells are collider floors.
5. *Stills apart from the numbers.* The manifests carry `numericalComplete` separately from `stillsWritten` and
   `stillsUsable`. "Every still written" now requires a structurally complete PNG (every chunk's length and CRC, IHDR
   first, image data, IEND last), and "game-camera stills usable" (replacing "show the scene") fails only on missing
   visibility measurements or a systematically dark set (over a quarter below the threshold, as the first run's 26 of
   33); its data lists every still's visibility. Individually dark stills are listed, not failed. `validate_points.py`
   reports NUMERICAL EVIDENCE and STILLS as two verdicts. It parses every still the same way (and checks the inflated
   image size), and recomputes each game still's darkness from the file's own pixels with the harness's metric instead of
   trusting the run's summary; a summary that disagrees with the pixels fails. P's stills are therefore now refused as
   systematically dark (26 of 33 recomputed, as `still-visibility-first-run.txt` measured), while its numerical evidence
   stays complete; P′'s 2 dark stills are listed. The failed verdicts recorded above are unchanged.
6. *Self-test.* 100 cases (94 damaged runs refused, each for the intended reason, and 6 baselines), adding: an object
   removed with its grid intersections kept, a dormant file for another area, a changed cell count, a cell moved between
   objects, a flat class forged in `worldY` only; a recorded floor-source count that disagrees, a row without it, a
   fallback claimed where the floor differs from the navmesh; a missing reload render height, hollow reload offsets and
   placements, a removed reload or first dormant column, a reload render-down moved 10 m, a doubled reload scene object, a harness reload verdict that disagrees,
   a missing reload signature; a truncated PNG, a 20-byte signature-and-trailer file, an invalid compression method under
   a valid CRC, every game still replaced by a dark image, and a harness darkness record that is incomplete, hides or
   invents dark stills; a recorded fallback count the dormant tables' rows contradict. On the final runs the first
   self-test attempt failed 11 cases, all fixture faults: the floor-source cases added a column that S″ already records
   and aimed at Oleg's (no fallbacks in S″), and the darkness cases edited only the legacy record name. The fixtures now
   damage whichever format the run carries, aimed at the area with fallbacks, and keep a native capture's own signature
   and reload verdict; that change touched no analysis script. With the cases added after the final confirmation passes
   (item 7), all 100 pass on P′ and S′ (`analysis-selftest.txt`) and on P″ and S″ (`final/analysis-selftest.txt`).
7. *Reload and dormant hardening after the Codex review of revision 3* (`codex-review-r3.md`): offsets and placements
   must be full records and must repeat exactly; a reload that lacks what its first measurement has is incomplete, never
   a reason to compare less; flatness is taken from the box itself and a `worldY` that contradicts the box is refused;
   the navmesh clearance is 2 m in Vordakai L1, not 3 m everywhere; and the class counts for named points (15 of 25
   under any lighting object, 12 under a candidate) and for parts (10 without a flat plane, 8 without any candidate).
   After the Codex confirmation pass (`codex-review-r3-confirm.md`): every reading of a reload point repeats exactly
   except what units change (raw ray lists compared without unit hits, render probes by distance and height, the dormant
   column by its scene objects), a run that records the dormant column must have it for every point, the PNG header's
   compression, filter and interlace methods are checked, a harness darkness record must cover every game still and list
   exactly the stills the pixels show dark, the dormant tables check the recorded fallback count, and the Vordakai L1
   and floor wording is corrected. After the second confirmation pass (`codex-review-r3-confirm2.md`): every point
   (and its reload) must record every field the other points of its run record, including the raw ray lists; the
   downward list must meet the floor and the first surface above it and the upward list both probes' hits (true of all
   66 measurements in P and P′); the dormant column must be complete and its counts consistent; a current-format
   darkness record must carry every still's value, its dark list must match those values, and a still the pixels show
   dark must be listed; the navmesh-fallback count must agree across rows, survey file and runtime record; the native
   PNG check requires non-empty image data. After the third confirmation pass (`codex-review-r3-confirm3.md`): the
   control point SL1 is again checked as a point (a structural slip in the previous commit had skipped it), every
   dormant column entry must carry its height and identity, the harness applies the same ray-list checks, identical
   stills for different points are refused as a frozen capture (none in P or P′), and each part's indoor class must agree
   between the survey file and the runtime record. After the fourth confirmation pass (`codex-review-r3-confirm4.md`):
   dormant entry heights must be numbers, the synthetic control's box, quad, removal and floor-render records must be
   present in full, a grid cell may lack a part only in an area that lists none, and no two stills of a run may be
   byte-identical across points or views. After the final confirmation pass (`codex-review-r3-final.md`, on `5eb0358`,
   with the final runs): a listed dormant height must match its own box, and each listed scene object must be an entry
   of the column's scene signature (all of them when the list is not capped), so a height cannot move without the
   signature the reload comparison uses; readings must be numbers or null, never booleans; the synthetic control's
   render records must show the probe ran; stills are compared by their decoded pixels, so a re-encoded copy of another
   frame is refused; a third-revision run must carry every required harness record, including "game-camera stills
   usable"; and each survey cell's part must be the one whose recorded bounds are nearest (the rule reproduces every
   label of S, S′ and S″), checked with the bounds against the runtime record, so relabelled cells cannot move between
   the indoor and outdoor denominators. After the re-confirmation of those fixes (`codex-review-r3-final2.md`, on
   `6b8756a`): every listed dormant entry that carries a box, unit-attached ones included, must have the box's height,
   and a third-revision entry must carry one; a render reading must follow from its fixed origin (up from floor + 0.5 m,
   down from floor + 60 m, the control floor read from floor + 2 m: height = origin ± distance, true within 0.001 m of
   every measurement in P, P′ and P″), and a miss has no height and no coverage; each still must be the file the harness
   hashed when the run ended (a swapped pair is refused; P's one still written after that hashing is noted); the "every
   still written" record must carry its count and an empty missing list; the survey grid's header must be a known layout
   and equal the runtime record's; and the runtime record must carry the parts it is checked against. After the third
   re-confirmation (`codex-review-r3-final3.md`, on `7b5a0d9`): the points file must equal the runtime record's own
   copy of the points (true of P, P′ and P″); a listed dormant entry must lie in the column it is listed for (its box
   within 0.4 m of the point, reaching above floor + 0.3 m and starting below floor + 12 m, the harness's own inclusion
   rule, true of all 181 boxed entries in P″); each part's indoor class must also agree with the inventory's blueprint
   part and, where written, the survey manifest (all 21 part entries agree in S, S′ and S″); only a run without the
   waiting still check may have unhashed stills, and only its last shots by the timeline; a run that measures dormant
   geometry must carry the dormant controls; and the harness's own stills verdict must agree with the pixels. After
   the fourth re-confirmation (`codex-review-r3-final4.md`, on `cbde6f0`): the runtime copy of the points is required;
   the capsule column's "clear to" and "first blocked" heights and blocker must agree (clear to 12 m: nothing blocked);
   the reload measurements must equal the points manifest's copy; the runtime record's checks must equal the
   timeline's log of them (so a removed or edited check record is refused); stills must be RGB, as Unity writes them;
   the survey manifest's part bounds join its classes as a witness; no two grid rows of an area may share a position;
   and a missing inventory is a refusal, not a crash. Each holds in every original run. After the fifth
   re-confirmation (`codex-review-r3-final5.md`, on `d58b9d2`): two of my previous rules refused valid evidence and are
   corrected (grid positions are unique by x, z and navmesh height, so stacked samples pass; a check difference that
   concerns only the stills no longer marks the numbers incomplete); each point's headline readings must equal the
   timeline's log of them (all 33 measurements in each run); the timeline's checks are compared with their data; a run
   whose harness writes the points or survey manifest, or the still records, must carry them; stills may hold only the
   image chunks Unity writes (a transparency chunk is refused); and a null runtime copy of the points is a refusal, not a
   crash. Self-test: 100 cases. None of these changes the harness, so S″ and P″ stand; every committed table and validation
   file regenerates byte for byte, except that P's validation now notes its one unhashed still (its last shot).

**Revisions.**
- Baseline `8954315856c8cd67a7ffeef1c8cc4872a1e0bf5a`.
- Revision 1: `76044dbd44fd6fcf7c996ac9b9ae74df7fec5398` (survey harness), `8b7f31509649af20d19aedcebe93ca731707aed9`
  (points harness), `0cc88de9f28c1e37c189f44bbf7eb5661a0e90a3` (docs).
- Revision 2 harness, test-only:
  - `ad485460389f2a831a316e558c93db66aa7ee35c`: dormant geometry, controls, completeness checks, fog-free stills.
  - `6d76ad64ea1af4bdd5e5d860dd2b0cf92af8efa1`: dormant census without `JObject.FromObject`.
  - `fb0a65cd35cdefb82306407e5d1464d34b519605`: stills check waits.
  - `9deb05e3a406b2576b31c818aafa3bef68f72060`: manifests, per-area dormant inventory.
  - `37ccac49ff07f164f1ac5aa921db4bd039724037`: `Ceiling` marker census.
  - `4ad3aaf`: scene-only repeat comparison.
  - `a7ec3e4`: after the Codex review, dormant control renderer heights, capsule control readings, repeat by scene
    signature, manifests' `complete` covering controls/stills/render errors, a checkpoint after every point. Built and
    gated; S′ and P′ ran on `37ccac4`; first run natively in S″ and P″.
- Revision 2 analysis: `a755d905f1eb0be7fb9e7d57f28c242514c42577`, `9921974ac181a98a87767b2c9fbc80436ae9539b`, `4ad3aaf…`
  (evidence), `c5d77eb` (report), `a7ec3e4` (strict scripts, self-test), and the commit carrying this version of the
  report.
- Revision 3: `e18ca57` (harness), `0d90bf3` (analysis), `c5bb914` (report, tables), `20b6ef4`, `0a6ce1c`, `c20103c`,
  `ae2299a`, `92a84cf` (each Codex pass's fixes); `85f739a` merges `main` after Sprint 06 (no force-push; the r01 and s06 scenarios both kept);
  `9ac4e15` merges the 0.1.2 metadata; the commit carrying this version of the report adds the final runs' evidence.
- The branch makes no product change. Its product DLL was the 0.1.1 release's (`1b066e5122d5a827…`) until the merge of
  `main`, and is now the 0.1.2 release's (`73a07e9098a7b2af…`, compared with the release zip).

**Tests.** `scripts/Test.ps1`:
- **Gate passed** on `8b7f315` (revision 1) and on `37ccac4` (the harness of S′ and P′): offline 320/320, build inputs 7/7,
  runtime-lab self-tests 78/78.
- Passed on every revision-3 commit (320/320, 7/7, 78/78) and, after `main` was merged in, on `85f739a` and on the
  final tree (offline 364/364, build inputs 7/7, runtime-lab self-tests 79/79; Sprint 06 added the extra tests).
- `scripts/Build.ps1` passed on every harness commit before its run.

**Instrument notes.**
- `RenderProbe`'s former `aboveReference` field used a wrong reference and is removed; render heights are `y − floorY`.
- The downward sweep reports the *top* of the first surface above the floor (scored "wrong height" where it differs from
  the underside).
- Render probes are 4° cones, not rays.
- Dormant boxes are conservative axis-aligned boxes.

**Native runs.** All on the isolated copy, under the neutral reservation, with Flight + harness only, fixture
`FLIGHT_FIXTURE_NO_MODS_SEED` `964da49c…`, no save written; every run restored cleanly and released the lane.
- `20261211T064032Z-r01-ceiling-survey` (S): passed.
- `20261211T065017Z-r01-ceiling-points`: **failed** at game start (Steam `DllNotFoundException: steam_api64` although the
  DLL is present); no harness result. The Sprint 06 session hit the same startup fault twice (08:26Z, 15:11Z), and each
  passed on retry: an intermittent fault of the test copy.
- `20261211T065053Z-r01-ceiling-points` (P): passed.
- `20261211T150453Z-r01-ceiling-survey`: **error**. The dormant census threw (`JObject.FromObject` on a dictionary in the
  game's Json.NET); the inventory and manifest were kept, and every new required check reported missing. Fixed in
  `6d76ad6`.
- `20261211T150708Z-r01-ceiling-survey`: **failed** one check, "every still written". The last plan still reached disk
  90 ms after the check; every data check passed. Fixed in `fb0a65c`. Its manifest also exposed the frozen-copy bug
  (`9deb05e`). Its data equals S′.
- `20261211T153038Z-r01-ceiling-survey` (S′): **passed**, every required check including the dormant controls.
- `20261211T153359Z-r01-ceiling-points` (P′): **failed** two checks, with every data and control check passing.
  - The reload repeat check compared all dormant objects; the differences are unit-attached. It now compares scene
    geometry only (`4ad3aaf`); verified offline on P′ and passed natively in P″.
  - Two game stills are dark (VT6, OS2), left failing on purpose. Under the revision-3 rule (stills judged apart from
    the numbers; only missing, corrupt or systematically dark stills fail) the same two would be listed, not failed; the
    run's recorded verdict stays as it was.
- Lane shared with the Sprint 06 session by "go"/"released" per slot.
- `20261211T224020Z-r01-ceiling-survey` (S″, final harness `85f739a`): **passed** every required check, first try (no
  startup fault). Every analysis script accepts it. Its dormant evidence reconciles exactly with its grid in all 13
  areas (35,639 cell intersections, against S′'s 35,631; every object whose count changed belongs to a creature or
  unit, which move: body colliders, selection volumes, skinned meshes, and four that the harness marks not
  unit-attached, an ambient crow's renderer and three cloth colliders), its
  lighting-setup coverage and part classes equal S′'s, and it records 6 navmesh-fallback cells.
- `20261211T224301Z-r01-ceiling-points` (P″, final harness): **passed** every required check, including the revision-3
  "reload repeat reproduced" (complete measurements, scene signature as a multiset) and "game-camera stills usable"
  (2 dark stills listed, VT6 0.012 and OS2 0.233, as the pixels show). `validate_points.py`: NUMERICAL EVIDENCE COMPLETE,
  reload comparison full and in agreement with the harness, STILLS USABLE. The score equals P's and P′'s.
- The harness built from `9ac4e15` is byte-identical to the one S″ and P″ ran (`3fbaee48…`): the merge after the runs
  changed only `Info.json`, and later commits change only documents, evidence and the offline self-test.

**Untested.**
- Survey evidence fabricated consistently across every record the run keeps (survey file, runtime record, manifest,
  inventory, timeline), or a duplicated grid row offset by about a millimetre: the offline scripts cannot detect these;
  they rest on the runs being the harness's own output.
- The dormant planes as exact surfaces (next experiment).
- A flyer actually re-based.
- Story-state variants of dormant objects.
- Stacked storeys (none found), the palace throne room proper, the exact tavern doorway centre, Old Sycamore's cross
  timbers in OS2.
- Areas beyond the 13 loaded; non-humanoid sizes.

**Review.**
- Revision 1 had one independent read-only Codex review ([`codex-review.md`](../evidence/r01/codex-review.md)): 3 high,
  3 medium and 1 low finding, all confirmed and corrected.
- Revision 2 (`c5d77eb`) was reviewed again by Codex, read-only ([`codex-review-r2.md`](../evidence/r01/codex-review-r2.md)). It judged
  corrections 1 and 3 complete, 2 and 5 partial and 4 incomplete. Its findings, all rechecked and confirmed:
  - **High:** a failed, empty survey passed `dormant_tables.py`; a point reduced to its id, removed area records, a
    failed reload or a faked dormant control passed `validate_points.py`.
  - **Medium:** Old Sycamore L1 has one dormant water plane; the PA3 arch renders; the palace grid minimum is 1.9 m; "one
    plane per room" was unsupported; the 34% includes cubes and fake-room walls; renderer heights and capsule control
    readings were unasserted; the repeat compared a count; manifests' `complete` ignored controls and stills; the
    exact-surface experiment's upward ray would miss an up-facing plane.
  - **Low:** roots first block at 3 m; 8,111 not 8,127; 24/36 not 23/35; SL3 differs by 0.031 m.

  All are corrected in `a7ec3e4` and this version of the report. The harness changes were built and gated, and first ran
  natively in S″ and P″.
- A Codex confirmation pass on `8e3bd74` ([`codex-review-r2-confirm.md`](../evidence/r01/codex-review-r2-confirm.md)) judged
  corrections 1, 3 and 5 complete and 2 and 4 partial. It found six remaining gaps, all now closed:
  - emptied grids with their counts kept passed the dormant tables;
  - a removed render height passed validation;
  - one table line still said "no dormant surface" for Old Sycamore L1;
  - the repeat signature ignored horizontal position (it now carries the world box);
  - an area removed from inventory, record and files passed despite an intact manifest (manifests are now cross-checked);
  - the self-test accepted any non-zero exit and was miscounted (it now requires a deliberate refusal: 16/16).

  The repeat signature and the other harness changes first ran natively in S″ and P″ (passed).
- Revision 3 (`c5bb914`) was reviewed by Codex, read-only ([`codex-review-r3.md`](../evidence/r01/codex-review-r3.md)). It
  reran every script and the self-test, reproduced the counts (5/15, 7/15, 26.6/27.9/33.6%, 35,631 intersections, the
  tavern ranges, 26/33 and 2/33 dark stills) and judged item 1 complete and items 2–5 partial. Its findings, all rechecked
  and confirmed, are addressed as revision 3 item 7 and in item 5: hollow offset and placement records and a removed
  reload dormant column passed; a 20-byte signature-and-trailer file and a set of all-dark game stills passed because the
  scripts trusted the trailer and the run's summary; `worldY` could forge a flat class; floor-source rows could be absent
  or physically impossible; the 3 m navmesh clearance, Oleg's "definite" fallbacks, the survey's "all collider" heights
  and two class counts were wrong.
- A Codex confirmation pass on `20b6ef4` ([`codex-review-r3-confirm.md`](../evidence/r01/codex-review-r3-confirm.md))
  reran the self-test (39/39) and judged the flatness, floor-source fixture and navmesh findings resolved and items 2–5
  still partial. Its new gaps (a removed *first* dormant column and a moved reload render-down passed; a PNG with an invalid
  compression method passed; an incomplete harness darkness record was taken as agreement; the dormant tables did not
  check the recorded fallback count; two wording slips) are closed as listed in revision 3 item 7.
- A second confirmation pass on `0a6ce1c` ([`codex-review-r3-confirm2.md`](../evidence/r01/codex-review-r3-confirm2.md))
  reran the self-test (44/44) and judged corrections 1 and 3 resolved and 2, 4 and 5 partial: emptied or deleted
  downward ray lists and an empty dormant column passed; a fallback count that disagreed only with the runtime record
  passed; a current-format darkness record without its values, or one omitting OS2 (0.236), passed; the native PNG check
  accepted an empty IDAT. All are closed as listed in revision 3 item 7.
- A third confirmation pass on `c20103c` ([`codex-review-r3-confirm3.md`](../evidence/r01/codex-review-r3-confirm3.md)),
  asked to separate material findings from forged-but-consistent inputs, judged corrections 1 and 4 resolved and found
  four material gaps in 2, 3 and 5: the control point SL1 reduced to its id passed (a loop slip in `c20103c`), a dormant entry
  without its height passed, a palace part stripped of its indoor class shrank the denominators, and one frame repeated
  as every level still passed. All are closed as listed in revision 3 item 7.
- A fourth confirmation pass on `ae2299a` ([`codex-review-r3-confirm4.md`](../evidence/r01/codex-review-r3-confirm4.md))
  confirmed the control-point fix (all 31 points, 5 routes and both reloads checked exactly once on both runs) and
  judged corrections 1 and 4 resolved. Its remaining material gaps (a null dormant height, a deleted control-removal
  record, part names cleared on grid rows, level stills replaced by up stills) are closed in `92a84cf`.
- A final confirmation pass on `5eb0358` ([`codex-review-r3-final.md`](../evidence/r01/codex-review-r3-final.md)), with
  the final native runs, regenerated all nine `final/` files byte for byte, reran the self-test (61/61), confirmed the
  `92a84cf` fixes, and judged corrections 1, 4 and 6 complete (integration, both native runs, gate, no product change,
  release DLL identity) and 2, 3 and 5 partial. Its material findings, each a damaged input that a script accepted: a
  reload dormant height moved without its box or signature, boolean readings and an emptied control render record (2);
  Oleg's upper floor relabelled as the outdoor part, shrinking the counts to 4/14 and 6/14 (3); level stills replaced by
  re-encoded up stills, and P″'s stills record deleted (5). Its low finding (the intersection difference attributed
  wholly to unit-attached objects) is corrected in §6. All are closed as listed in revision 3 item 7.
- A re-confirmation on `6b8756a` ([`codex-review-r3-final2.md`](../evidence/r01/codex-review-r3-final2.md)) regenerated
  all 28 committed tables and validation files byte for byte, reran both self-tests (68/68), confirmed every damaged
  input of the previous pass and its variants refused (a box moved with its height, RGBA re-encodings, other required
  records deleted, a bounds edit on one side only) and the low finding resolved. Its new material findings, each with
  a surviving contradiction: a unit-attached reload height moved against its own box, a render height added to a miss,
  and a control render distance removed (2); Oleg's runtime part record removed with the file's class flipped, and a
  survey header with two columns swapped (3); every up and level still swapped against the harness's own hashes, and
  the still-written record reduced to its name (5). All are closed as listed in revision 3 item 7.
- A third re-confirmation on `7b5a0d9` ([`codex-review-r3-final3.md`](../evidence/r01/codex-review-r3-final3.md))
  found every earlier damaged input refused, the six unmodified runs reproduced, both self-tests at 77/77 and all 28
  regenerated files identical. Its remaining findings, each an edit contradicted by another record the run keeps: TV4's
  render reading copied into TV3 (against the runtime copy of the points) and a unit box moved 1,000 m with its height
  (against the column's inclusion bounds) (2); Oleg's upper-floor class flipped in both the survey file and runtime
  record (against the inventory and manifest) (3); a swapped still pair with its hash entries removed (5); and, low, the
  dormant-control record removed and the harness's stills verdict set to failed. It noted that a real export or
  association fault could produce each pattern, and that the original captures show none of them (the point copies
  and classes agree; every original box meets the inclusion bounds). All are closed as listed in revision 3 item 7.
- A fourth re-confirmation on `cbde6f0` ([`codex-review-r3-final4.md`](../evidence/r01/codex-review-r3-final4.md))
  found every damaged input of the third pass refused, all six runs reproduced, both self-tests at 84/84 and all 28
  files identical. Its remaining findings again pair an edit with a record that contradicts it: the runtime copy of
  the points deleted before a copied render reading, and a stale capsule reading against its own first block (2); a
  reload unit box moved 0.5 m against the manifest's copy (2); bounds expanded in both survey records against the
  manifest, and a replayed grid row (3); stills swapped after removing their hashes and the still check, which the
  timeline still logs, and an RGBA re-encoding (5); and, low, a crash on a missing inventory. All are closed as listed
  in revision 3 item 7.
- A fifth re-confirmation on `d58b9d2` ([`codex-review-r3-final5.md`](../evidence/r01/codex-review-r3-final5.md))
  found every damaged input of the fourth pass refused, all six runs reproduced, both self-tests at 93/93 and all 28
  files identical. It found two of the previous round's rules too strict (stacked samples refused as repeated
  positions; a missing still check marking the numbers incomplete), and further edits each contradicted by a surviving
  record: a capsule reading changed in both point copies against the timeline, manifests omitted before coordinated
  edits, a near-duplicate grid row 1 mm from another, a transparency chunk, and a check count changed only in the
  timeline. It classed every finding that changes a number as needing damage to two or more records, except the 1 mm
  near-duplicate row, which no rule on the stored, rounded coordinates can tell from a real neighbouring sample (left
  open; see §6 Untested). The others are closed as listed in revision 3 item 7.
- A sixth re-confirmation on `c68cfd8` ([`codex-review-r3-final6.md`](../evidence/r01/codex-review-r3-final6.md))
  found all six runs reproduced, both self-tests at 100/100, all 28 files identical, and every fifth-pass input
  refused, and still judged corrections 2, 3 and 5 partial. **Open, not fixed in this revision:**
  - (2) a probe-B height kept while its hit and overhead height are null (edited in both point copies and the
    timeline), and a placement jump that contradicts its surface minus floor (both point copies);
  - (3) the 1 mm near-duplicate grid row, which Codex shows could be detected from the recorded bin size (both samples
    over 52 mm from any bin face); a dropped collider-name index with its hit kept; a bin count changed in the survey
    file only;
  - (5) a duplicated or swapped still check, or a deleted survey still check, refusing valid numbers (suppression,
    no changed value);
  - (low) a null element in the runtime points array or a truncated timeline line crashing the validator; a deleted
    null key in a timeline event passing.

  Codex notes that each would take an export fault or edits of the evidence; none appears in the original runs, which
  reproduce every published number.

**Lab state.** After each run the Flight lock and the neutral reservation were released, copy Mods were empty and loader
settings restored. Other worktrees and sprint branches are untouched.

**Private.** Decompiled sources, raw run evidence (JSON captures, full-size stills, logs, inventories) and the fixture
save stay local to the lab and are not committed.

---

## 7 · Stills

Reduced from the native runs (960 px JPEG). Magenta is the render probe's clear colour: **magenta means nothing was
rendered in that direction**, so an all-magenta "up" still is an open top. "Up" stills look straight up from 2 m above the
floor; "game" stills use the ordinary camera; plan stills render the area straight down from above. The first points
run's game stills were black: the game's fog of war hides everything the party has not explored, and 26 of its 33 game
stills are under 25% visible (`still-visibility-first-run.txt`). They are withdrawn. P′ switches fog of war off for each
game still and restores it, as the game's own doll room does, and measures every still: 31 of 33 show the scene; VT6
(black occluder) and OS2 (dark cave, 0.234) are the two below the threshold (`still-visibility-rerun.txt`). The stills
illustrate and measure nothing, so from revision 3 they are judged apart from the numerical evidence: a missing or
corrupt still fails, as does a systematically dark set (over a quarter of the game stills below the threshold), but an
individually dark still is listed, not failed. `validate_points.py` measures the darkness from each file's own pixels. Game stills
from P′ are named `P2-…`; up, level and plan stills use the harness's own camera and are unaffected by fog of war.

| Still | Shows |
|---|---|
| [P-PA1-up](../evidence/r01/stills/P-PA1-up.jpg), [P-PA2-up](../evidence/r01/stills/P-PA2-up.jpg) | Palace hall and side chamber: nothing active overhead (dormant planes do not render) |
| [P-PA3-up](../evidence/r01/stills/P-PA3-up.jpg) | Palace doorway: the arch, then open |
| [P2-PA1-game](../evidence/r01/stills/P2-PA1-game.jpg), [P2-PA3-game](../evidence/r01/stills/P2-PA3-game.jpg) | PA1 fountain hall and the PA3 doorway in the game camera (P′, fog of war off for the still) |
| [S-plan-IrovettiPalace-0](../evidence/r01/stills/S-plan-IrovettiPalace-0.jpg) | Palace from above: every floor visible, no roof |
| [P-OS1-up](../evidence/r01/stills/P-OS1-up.jpg), [P-OS2-up](../evidence/r01/stills/P-OS2-up.jpg) | Old Sycamore cavern and tunnel: no cave roof |
| [P-OS4-up](../evidence/r01/stills/P-OS4-up.jpg) | Under `CameraBlock (6)`: nothing rendered (the collider is invisible) |
| [P2-OS1-game](../evidence/r01/stills/P2-OS1-game.jpg), [S-plan-OldSycamoreDungeon_FirstLevel-0](../evidence/r01/stills/S-plan-OldSycamoreDungeon_FirstLevel-0.jpg) | Old Sycamore in the game camera and from above |
| [P-VT6-up](../evidence/r01/stills/P-VT6-up.jpg), [P2-VT6-game](../evidence/r01/stills/P2-VT6-game.jpg), [P2-VT2-game](../evidence/r01/stills/P2-VT2-game.jpg) | Vordakai L2 overhang (the game camera sees the black `Black_Plane` occluder over it: dark by design, 0.007 visible) and the L1 corridor arch |
| [S-plan-VordakaiTombLevel1-0](../evidence/r01/stills/S-plan-VordakaiTombLevel1-0.jpg) | Vordakai L1 from above |
| [P-SL2-up](../evidence/r01/stills/P-SL2-up.jpg), [P2-SL2-game](../evidence/r01/stills/P2-SL2-game.jpg) | Under the Stag Lord hall: walls and beams render, the single-sided roof does not |
| [S-plan-StagLordFort-0](../evidence/r01/stills/S-plan-StagLordFort-0.jpg) | Stag Lord fort from above: the roofs are seen from this side |
| [P-TV1-up](../evidence/r01/stills/P-TV1-up.jpg), [P2-TV1-game](../evidence/r01/stills/P2-TV1-game.jpg), [S-plan-CapitalTavern_Indoor-0](../evidence/r01/stills/S-plan-CapitalTavern_Indoor-0.jpg) | Tavern: open top, 3.4 m walls |
| [P-TR2-up](../evidence/r01/stills/P-TR2-up.jpg) | Throne room chandelier `luster_04` with the roof truss above |
| [P-SC2-level](../evidence/r01/stills/P-SC2-level.jpg), [S-plan-SpiderCave-0](../evidence/r01/stills/S-plan-SpiderCave-0.jpg) | SpiderCave's outdoor clearing at the Sprint 1 surface height |

## 8 · Rerun

Diagnostic code on this branch: `tools/RuntimeHarness/CeilingResearch.cs` (probes, survey, points, controls, render
probe, stills), `tools/RuntimeHarness/CeilingPoints.cs` (the 31-point sample set and routes), one dispatch line in
`ElevationScenario.cs` for scenarios named `r01-*`, and the two scenario names and required checks in
`scripts/runtime/Invoke-NativeScenario.ps1` / `FlightLab.Common.ps1`. They are test-only; the product is unchanged.

Native runs use only the isolated copy and take the neutral reservation (`docs/NATIVE-RESERVATION.md`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeScenario.ps1 -Scenario r01-ceiling-survey -TimeoutMinutes 27
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeScenario.ps1 -Scenario r01-ceiling-points -TimeoutMinutes 25
```

The fixture is the DATA prologue fixture (`FLIGHT_FIXTURE_NO_MODS_SEED`); no save is written. Raw evidence lands in
`<lab>\evidence\native\<runId>\`:
- survey: `r01-environment.json`, `r01-inventory.json`, `r01-survey-manifest.json`, `r01-survey-<area>.json`,
  `r01-dormant-<area>.json`, `r01-plan-*.png`
- points: `r01-points-manifest.json`, `r01-points.json`, `r01-<id>-{up,level,game}.png`
- both: `runtime-result.json`, `run-summary.json`

Each scenario fails named required checks for anything planned but not measured. A failed run still keeps every file
written up to the failure, and its manifest says what is missing.

Offline analysis uses Python 3, standard library only, run with `-I`. Each script refuses incomplete input (exit 1, with
the list of problems) and writes nothing:

```powershell
python -I tools/research/r01/survey_tables.py   <survey-run-dir> docs/evidence/r01            # summary, rates, classes, validation
python -I tools/research/r01/dormant_tables.py  <corrected-survey-run-dir> docs/evidence/r01  # dormant objects and coverage
python -I tools/research/r01/validate_points.py <points-run-dir> [out.txt]                    # numerical evidence, then stills (two verdicts)
python -I tools/research/r01/make_samples.py    <points-run-dir> docs/evidence/r01/samples.csv docs/evidence/r01/interpretations.json
python -I tools/research/r01/score.py           <points-run-dir> docs/evidence/r01/interpretations.json [out.txt]
python -I tools/research/r01/near.py            <survey-run-dir> <Area> <x> <z> <radius>     # grid cells near a point
powershell -NoProfile -File tools/research/r01/still_visibility.ps1 <points-run-dir>          # game-still darkness
python -I tools/research/r01/selftest.py        <points-run-dir> <corrected-survey-run-dir>  # the scripts refuse damaged runs
```

The committed files came from these commands:
- S: `survey-*.txt`, `survey-summary.json`
- S′: `survey-rerun/`, `dormant-*.txt`
- P: `score.txt`, `points-validation.txt` (numerical evidence complete; stills refused as systematically dark, so the
  command exits 1 after writing both verdicts), `still-visibility-first-run.txt`
- P′: `samples.csv`, `score-rerun.txt`, `points-validation-rerun.txt`, `still-visibility-rerun.txt`
- P′ and S′: `analysis-selftest.txt`
- S″ and P″ (final harness): `final/` holds the survey tables, dormant tables, `points-validation.txt`, `score.txt` and
  `samples.csv` (labels `interpretations.json`), and `final/analysis-selftest.txt` (the self-test run on P″ and S″)

The Appendix A source trace was read from a local ilspycmd 9.1 decompile of the copy's pinned assemblies, which is
never committed.

---

## Appendix A · Q1 source trace: what Owlcat authored, and what reads it

Source: local decompile of the copy's pinned `Assembly-CSharp.dll` (`3b6450ff…`, MVID `07fa1e4d…`) and
`Assembly-CSharp-firstpass.dll` (`069a7362…`); runtime values from survey run `20261211T064032Z-r01-ceiling-survey`
(S-RUN) unless stated.

| # | Candidate (type.member / asset) | Scope | Units, origin | Real value | Consumer | Is it a ceiling? |
|---|---|---|---|---|---|---|
| A1 | `BlueprintAreaPart.m_IndoorType` (enum) and derived `IsIndoor` (`m_IndoorType != None` or ≤1 time-of-day light scene) | area part | enum | 296 parts explicit (`IndoorLikeEvening`, `IndoorLikeNight` …), 75 implied by one light scene, 249 outdoor (S-RUN inventory) | `LocalMapArea.IsIndoor` → `RenderingManager.ApplySettings` (post-process choice), `LocalMapRenderer.InstantiatePPLight` (map light); `SceneLoader` (weather forced Normal indoors) | No. Lighting/weather class. Useful to pick a default, not a height. Counterexample: Stag Lord fort's outdoor part has real roofs; SpiderCave's area mixes an outdoor clearing and an indoor cave part |
| A2 | `LocalMapArea.m_Bounds` / `m_CameraBounds` (scene `Bounds`, Y extent) | area part (scene object) | metres, world | Y −25…25 in 15 of 21 surveyed LocalMapAreas (a default box); Oleg's interiors 25.2…33.5 / 26.8…31.5; throne room 0.8…20.8; tavern −8.8…41.2 for both storeys | `LocalMapRenderer.UpdateCamera` (frames the map camera; Y size only sizes the frustum), `LocalMapArea.GetClosest` (Y ignored: `point.y = bounds.min.y`) | No. Mostly default; never used to clip roofs |
| A3 | `FogOfWarBlocker.HeightMinMax` (computed at `OnEnable` from the blocker polygon or mesh: min/max Y ± `Height`) | wall/obstacle blocker | metres, world | per blocker; recorded per point in the points run | `LineOfSightGeometry` (2D LOS: a segment blocks only if its top ≥ the viewer's eye height) | No: wall tops for line of sight. Bounds walls, not roofs; potentially useful as a room-height hint |
| A4 | `RecastGraph.walkableHeight` (navmesh bake) | area graph | metres | 3 in 12 of the 13 surveyed areas, 2 in Vordakai level 1 (S and S′ `navGraphs`) | navmesh bake only (Voxelize) | No. A bake-time lower bound (2–3 m) over baked geometry; says nothing above it |
| A5 | `GridGraph` (second graph, `nodeSize` 0.5, `maxSlope` 90) | area | — | present in every surveyed area | pathfinding | No height data |
| A6 | `AbilityCustomFly.MaxHeight` | ability | metres above ground | 1 blueprint: `FlyTest` (`cdcf060b…`), 15 m | `Deliver` sets `FlyHeight = curve × MaxHeight`, no overhead test | Native flight ignores ceilings; only a test ability uses it |
| A7 | `BlueprintArea` fields, `BlueprintAreaPart` components | area | — | components are scripting triggers (`ActivateTrigger` 561, `SummonPoolTrigger` 243, …); no height-bearing field | — | No |
| A8 | `CameraRig.ClampByLevelBounds`, `CameraZoom` | camera | — | — | camera position/zoom | Camera bound only |
| A9 | Weather `LocationWeatherData` / `WeatherSystemRainProfile` (rain-occlusion raycasts down from bounds top) | weather | — | — | rain particles | Indoors weather is switched off by class (A1), so the game never tests cover indoors |
| A10 | Scene helper colliders (found by the probes): `CameraBlock (n)`, `CameraPlane`, `Cube` on layer 4 `Water`; `corner_tower_camera_collider*` layer 4; `Black_Plane` on layer 0 | scene | world | e.g. `CameraBlock (6)` 1.2–5 m over Old Sycamore floor; `Black_Plane` ~6 m over Vordakai L2 floor | camera (layer 4 is in the camera rig's mask 4194576 = layers 4, 8, 22) / visual occluders | No. Camera and visual helpers; misleading to a stand-alone overhead probe |
| A11 | Structural meshes with collision overhead | scene | world | `restov_throne_room` ~16.4 m over the throne aisle; palace/Vordakai arches 4.8–5.0 m; Stag Lord hall roof `main_terem4` 6–16 m; watch-tower platforms ~4 m; chandeliers `luster_*` ~7.5 m | physics (placement mask includes layer 0) | Yes where present, but sparse: the surveyed interiors have no roof over most floor |
| A12 | Dormant lighting-setup surfaces (found in revision 2): `FakeObjects/Ceilings/*` (palace), `FakeObjectsAndBlockers/Ceiling/Quad` (tavern), `LightmapSetup/FakeObjects/Ceilings/Room*` (Vordakai L2), `LightStatic/Ceiling` (Stag Lord indoor, Oleg's), `LIGHT_SETUP*/Static/*` (throne room, Old Sycamore L2) | scene objects, per room | metres, world; flat planes (mostly mesh collider + renderer, layer 0 or 8) | 0.8–9.4 m above the cells they cover (part medians 3.2–6.0 m for flat or ceiling-named candidates; the lowest over tavern stairs); flat planes over most of 5 of 15 sampled indoor parts, ceiling-named non-flat objects over 2 more; none in Old Sycamore L1, Vordakai L1, SpiderCave's cave, palace cellar/chambers (S′, `dormant-coverage.txt`) | none: disabled before play, no code reference (decompile searched); names indicate the lightmap bake | Not read as a ceiling by anything; the closest thing to an authored room height. Candidate seeds after an exact-surface check (§3a, §5) |
| A13 | `Ceiling` (`MonoBehaviour` in Assembly-CSharp-firstpass, empty `Start`/`Update`) | component | — | attached to no object in any of the 13 loaded areas (S′ census) | none | No |

Unused but potentially useful: A12 (dormant lighting planes per room), A3 (wall-blocker tops per room), A1 (default
selection), A11 structural overhead meshes where they exist.

Negative-finding limits: assemblies fully searched by name (`ceil|roof|indoor|outdoor|height`) and by every physics
query call site (44 files); blueprint fields read through the runtime inventory of all 517 `BlueprintArea`s (627
parts) and every `BlueprintAbility` for `AbilityCustomFly`. Scene contents were inspected only for the 13 loaded areas,
by active collision, rendering and (revision 2) shape-based dormant collider and renderer enumeration with positive
controls. The revision-1 inactive-collider enumeration relied on empty `Collider.bounds` and is withdrawn. Not inspected: asset bundles offline (no Unity asset
tool on DATA), editor-only data stripped from the build, scenes not loaded.
