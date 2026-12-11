# KF-RESEARCH-01 · Ceiling heights in Pathfinder: Kingmaker

Research only: no product change and no flight restriction implemented. The product DLL built from this branch is
byte-identical to the 0.1.1 release; the branch adds test-only harness scenarios, this report and reduced evidence.
Evidence status: **sufficient to
choose the design direction (interiors need authored limits; live geometry is a local-obstacle layer); partial for the
capsule detector's accuracy, the re-basing guard and the size of the authoring job** (see §5–6).

Game: Pathfinder: Kingmaker 2.1.7b in the lab's isolated copy, `Assembly-CSharp.dll` `3b6450ff…5afb` (MVID
`07fa1e4d…`), matching `references/game-identity.json`; loader UMM 0.33.0.0 runtime / 0.31.1 compile pin, Harmony12
1.2.0.1 (`aa1cd483…`). Baseline `main` = `8954315856c8cd67a7ffeef1c8cc4872a1e0bf5a` (charter v1.2), no later commits.

Evidence IDs: **S** = survey run `20261211T064032Z-r01-ceiling-survey` (inventory + 15,498-cell headroom grid over 13
areas, plan stills); **P** = points run `20261211T065053Z-r01-ceiling-points` (31 named points, 5 routes, synthetic
controls, reload repeat, up/level/game stills per point). Data files named without a path below are in
[`docs/evidence/r01/`](../evidence/r01/): `samples.csv` holds every point; `score.txt` the per-method scoring;
`survey-rates.txt` / `survey-summary.json` / `survey-classes.txt` the grid statistics; `interpretations.json` the
per-point labels. Reduced stills are in §7; raw run evidence stays local to the lab (`docs/VALIDATION.md`).

---

## 1 · Verdict

**Palace and caves first.** Irovetti's palace and the Old Sycamore caves have **no ceiling in the game's data at all**.
The scenes are built as cut-away sets for the top-down camera: walls rise to a few metres and stop; nothing is modelled,
rendered or collidable above the rooms. Looking straight up from the palace hall, side chamber and doorway, and from the
broad cavern and the narrow tunnel, shows nothing within 200 m (P stills `PA1/PA2/OS1/OS2-up/level`); top-down renders
show every floor directly (S `r01-plan-*`). The same holds for Vordakai's tomb, the capital tavern, Jamandi's throne
room, Oleg's interiors, the Stag Lord hall interior and SpiderCave's cave. A "ceiling" over an interior is therefore not
something Flight can *find*; it is something Flight has to *define*.

- **What Owlcat authored** (member-level table: Appendix A). No ceiling height, upper surface or air volume per floor, room or area exists in the
  assemblies or the 517 area blueprints. Owlcat authored (a) an indoor/outdoor **lighting class** per area part
  (`BlueprintAreaPart.m_IndoorType`, or ≤1 light scene), read by post-processing, the local map and the weather switch,
  never as a height; (b) **wall-top heights for line of sight** (`FogOfWarBlocker.HeightMinMax`, compared with eye
  height in the 2D LOS) — the only authored number that bounds a room vertically, and it bounds walls, not the space
  above; (c) a navmesh bake clearance of 3 m (`RecastGraph.walkableHeight`) — a lower bound only; (d) one native flying
  ability (`FlyTest`, `AbilityCustomFly.MaxHeight` 15 m) that never tests for cover.
- **What Flight can reliably infer.** Inside Flight's band (0.5–9 m altitude, ~1.9 m humanoid body above that), the
  obstacles that *do* exist — doorway arches and lintels (4.7–5.0 m), chandeliers (~7.5 m), posts and braces (~3 m),
  rock overhangs (~6 m), eaves and tower platforms (4–6 m), wall tops — are detected by a **capsule overlap/sweep against
  collision**, the best of the five methods tried: 29 of 31 points, every in-range obstruction found (P, `score.txt`).
  That score is partly self-graded (the PA4 and TV3 labels lean on the capsule; 27 of 29 without them), its two errors
  are camera helpers, and whether a layer filter removes them without new misses is **not verified** (the harness kept
  only the first overlap). It is the right candidate to prototype, not a validated detector. Open sky outdoors is confirmed where the part is outdoor and nothing
  is above (SL1, SC2).
- **What still needs manual work.** The vertical limit of every indoor and cave part (none exists in the data), the
  exceptions where the game's class misleads (an `IndoorLikeEvening` palace part containing an open courtyard; SpiderCave
  mixing an outdoor clearing and a cave), and the rare helper collider that coincides with real geometry.
- **What remains uncertain.** How well wall-top heights can seed per-part limits across all 267 named indoor static scenes (352 indoor parts)
  (they were present near samples in 6 of 7 sampled interior areas, absent in the throne room); stacked storeys (none
  found: the tavern's and Oleg's upper floors are separate regions beside, not above, the ground floor); and the native
  re-basing hazard below, measured as ray geometry but not yet by flying a unit.

**Two hazards the current probe cannot see.**
1. *Upward rays miss real cover.* Collision and render meshes are mostly single-sided. The Stag Lord hall roof is seen
   from above at 16.2 m but not from below by either upward probe or by rendering (SL2); a real rock overhang at 6 m in
   Vordakai 2 is missed by both upward probes at all 9 lateral positions (VT6); a chandelier and a post are missed by the
   centre ray between their parts (TR2, TV4). The synthetic single-sided quad reproduces this exactly (P `CTRL-synthetic`).
2. *The engine re-bases altitude on overhead surfaces.* `UnitEntityView.ForcePlaceAboveGround` finds the ground with
   the placement mask from 1 m above the unit's **current** position. Wherever a layer-0/8/21 surface lies between the
   floor and altitude + 1 m, that surface becomes the new reference floor and the unit is placed altitude metres above
   *it*. Measured candidates: chandelier top +7.65 m (TR2, from 7 m), arch tops +5.70 m (VT2, from 5 m), the Vordakai
   `Black_Plane` +6.04 m (VT6, from 7 m), eaves +7.0 m (SL3), tower platform +4.1/+7.6 m (SL5), wall ledge +3.48 m (PA4,
   from 3 m): 6 of 31 points. While the unit *moves*, `UnitMovementAgentBase.Move` casts the same mask from 2 m above
   the *shifted* raised position (then a 0.4 m sphere cast), so the band widens to altitude + 2 m along a route: at VT6 a
   5 m flyer standing still keeps its floor, but moving it would start the cast at +7 m, above the plane at +6.04 m.
   `ForcePlaceAboveGround` also retries from +5 m to +95 m when its first cast finds nothing. These are candidate
   surfaces from ray geometry. (Source inspection + measured ray
   geometry for the standing case; not yet observed on a flying unit.)

## 2 · Area matrix

Planned vs tested: every target loaded through the game's own transition (`Game.LoadArea`, no autosave) from the DATA
prologue fixture, paused for measurement; scenes confirmed loaded (S/P `scenes`, `localMapAreas`). Direct-load limits:
story-gated dynamic scenes may differ from a real playthrough (doors, props, NPCs); static geometry (walls, arches,
roofs) is in the static scenes and loads unconditionally. Arrival: in P every area reached ordinary play (`Default`, no
dialog) before the harness paused it; S kept no per-area load record, but each surveyed area's grid and plan stills
show its scenes present.

| Target | Tested (points) | Planned rooms covered | Usable metadata | Geometry reliability | Counterexamples | Confidence | Proposed fallback |
|---|---|---|---|---|---|---|---|
| **Irovetti's palace** (`IrovettiPalace`, part `IrovettiPalace` IndoorLikeEvening) | PA1 central hall (turned out to be a colonnaded courtyard), PA2 side chamber, PA3 doorway under arch, PA4/PA5 either side; route R-PA | throne room **not identified** (labelled "hall" from the plan; the still shows a courtyard). Side chamber, doorway: yes | Indoor class (yes, but includes an open courtyard); LOS wall tops 5.8–7.7 m | No ceiling anywhere (S: 2.9% of 1,137 cells have structural overhead ≤12 m, all arches); arches found by column/render, centre rays miss at PA3 | PA3 centre miss; PA4 re-base +3.48 (PA4 is 1.1 m off the navmesh, against a wall); R-PA at 5 m: ends clear, first contact a wall column beside the arch, then the arch | High that there is no ceiling; medium on room identity | Per-part authored limit; live capsule check for arches |
| **Old Sycamore caves** (`OldSycamoreDungeon_FirstLevel`, IndoorLikeNight) | OS1 broad cavern, OS2 narrow passage, OS3 ramp (15.3→18.2 m floor), OS4 under camera helper | all three planned kinds | Indoor class; LOS cave-wall tops 5–12 m | No cave roof anywhere (S: 0 structural overhead in 1,742 cells; level 2: 5 in 1,403) | Probe B reads 0.4–2.0 m on `CameraBlock (6)` (layer 4) at OS4 — a pure camera helper; OS3 down sweep/column fooled by `CameraBlock (5)` | High | Per-part limit; filter layer 4 |
| **Vordakai's tomb** (L1 `VordakaiTombLevel1`, L2) | VT1 main chamber, VT2 corridor under arch, VT3/VT4 beside, VT5 stairs, VT6 L2 overhang; route R-VT | main chamber, corridor, stairs (no overlapping floor exists) | Indoor class; LOS tops 6–12 m | Rooms open above; arch 5.01 m consistent (6/8 offsets); real overhang in L2 missed by upward probes | VT1 render-up 1.3 m from a visual-only glow; VT6 missed by A/B; `Black_Plane` (layer 0, in the placement mask) both coincides with real rock and would re-base a flyer | High (L1), medium (L2 caves) | Per-part limit + live capsule; helper list must not be name-based |
| **Stag Lord's fort** (`StagLordFort`, outdoor; `StagLordFort_Indoor`) | SL1 open courtyard, SL2 under hall roof, SL3 eaves, SL4 outside eaves, SL5 under watch tower; route R-SL | courtyard, covered structure, boundary | Outdoor part has real roofs; the hall's interior is a separate indoor part (roofless, 90 cells, nothing overhead) | Roof single-sided: seen from above only (down sweep 15.5–16.7 m at 8/8 offsets; upward probes 1/9; render-up 0) | SL2 missed by every upward method; eaves slope 3.9–7.5 m across 2 m | High | Outdoor = sky + live capsule (catches single-sided roofs) |
| **Ordinary tavern** (`CapitalTavern_Indoor`) | TV1 common room, TV2 back room, TV3 doorway (estimated, lands beside the wall), TV4 post with braces, TV5/TV6 doorway sides; route R-TV | common room, smaller room, beam/post; doorway approximate | Indoor class; LOS wall tops **3.4 m** | No ceiling; walls 3.4 m tall; upper floor is a separate region | R-TV: blocked at 3 m altitude by the wall top, clear from 5 m — a flyer passes **over** the wall into the next room | High | Per-part limit (wall-top derived) |
| Jamandi throne room (fixture area, substitute control) | TR1 aisle, TR2 chandelier, TR3 nave; route R-TR; reload repeat | — | Indoor class; **no LOS blockers within 12 m** of samples | No ceiling; ridge beam 16.4 m; chandeliers 7.5 m | TR2: centre rays thread the chandelier; re-base onto it from 7 m | High | Per-part limit (no wall-top seed available) |
| SpiderCave (Sprint 1 area `b10e8651…`) | SC1 cave part, SC2 outdoor clearing at the S1 surface Y 0.275 | — | Area mixes outdoor (`SpiderCave`, 4 light scenes) and indoor (`SpiderCaveIndoor`) parts | Cave part: nothing overhead at 489/489 cells | — | High | as above |

**Sprint 1 `- / -` revisited.** Run `20261128T055509Z` measured one XZ position three times (before, raised, restored:
same surface 0.275); it is not three locations. Its committed still (`docs/evidence/s01a/…-02-elevated.jpg`) shows an
open grassy clearing under the sky, and Y 0.275 matches 23 cells of SpiderCave's *outdoor* part and none of its cave
part (S). So the reading was open sky, not evidence that a cave lacks a roof. SC2 is a nearby reproduction (same area,
same surface height; exact XZ unrecoverable: the DESKTOP raw evidence is not on DATA) and reads null/null again. The
SpiderCave area does not overlap another sample.

**Historical probes on DATA.** 633 earlier result files carry NativeProbe readings: ThornRiverCamp and the tutorial
encounter always null; the throne room null except the ridge beam (16.40 m). Consistent with P.

## 3 · Validation detail

**Instrument controls (P `CTRL-synthetic`, open courtyard SL1).** Box (renderer + box collider) 3 × 0.2 × 3 m with
underside 5.00 m: A 5.00, B 5.00, down sweep top 5.20, render-up 5.00, column clear to 4 m. Single-sided quad facing up
at 7.00 m: A null, B null, render-up null (all three miss, as expected for back faces), down sweep 7.00, render-down
7.00, column clear through 7 m (first blocked test 8 m). Render of the floor from 2 m: 1.994 m. After removal all probes null again. Global physics
settings untouched (`queriesHitBackfaces` false, `queriesHitTriggers` true, recorded).

**The two existing probes compared.** A = placement mask 2097409 (layers 0 Default, 8 Ground, 21 GroundNoCamera),
*including* triggers (global setting true), not skipping units. B = all layers, triggers ignored, skipping colliders
under a `UnitEntityView`. Differences seen: B hits layer-4 camera helpers (`CameraBlock`, `Cube`), layer-14 trees and
rocks and ambient critters (`CritterCentipede`, layer 9 — not a `UnitEntityView`); A misses all of those and also any
real cover on other layers. Neither sees a surface from its back face. Survey: B structural hits 162 / 15,498 cells,
B helper hits 100, structural cover seen only from above 246, helper seen only from above 124 (`survey-classes.txt`).

**Per-method score on the 31 labelled points (P, `score.txt`).** Labels: presence of overhead from the up/level stills
(independent); heights from cross-method agreement (so height agreement is not fully independent for render-up and
column, and the PA4/TV3 labels lean on the column). The column is scored with a wider window (first blocked height
−1.3/+1.0 m of the label) because it steps in whole metres; rays use ±0.6 m. The downward sweep uses `RaycastAll`,
which returns one hit per collider, so it reports the top face of the first collider from above and hides that
collider's lower surfaces (SL5 reports the tower roof at +7.6 m, not the platform at +4.1 m). 21 points clear within 12 m, 10 with an in-range obstruction.

| Method | Correct | Missed known cover | Misleading hit | Wrong height |
|---|---|---|---|---|
| A (original, placement mask) | 25 | 6 (TR2, PA3, PA4, VT6, TV3, TV4) | 0 | 0 |
| B (original, all layers) | 24 | 6 (same) | 1 (OS4 camera helper) | 0 |
| Downward sweep | 23 | 3 | 2 (camera helpers) | 3 (reports tops, not undersides) |
| Render up (4° cone) | 28 | 1 (TV3 wall edge) | 2 (VT1 glow, VT4 sconce) | 0 |
| Capsule column (r 0.4 m, floor+0.3 → 12 m) | 29 (27/29 excluding PA4, TV3) | 0 | 2 (camera helpers) | 0 |

Above Flight's band: TR1 beam 16.4 m and SL2 roof 16.2 m (both "verified clear through 12 m"; the SL2 roof is missed by
every upward method). A miss is reported only as "no qualifying hit"; open sky is claimed only for SL1 and SC2.

**Floors.** GroundBelow agreed with the navmesh within 0.3 m at every point (no ambiguous floor); no point started
inside a collider; no inactive or disabled collider lay above any point (615–2,651 inactive colliders per area checked).

**Lateral offsets (±0.5, ±1 m).** Changes within 1 m: TR1 beam 6/8; TR2 chandelier 1/8; PA3 arch 2/8; VT2 arch 6/8
(one offset at 4.39 m); SL3 eaves 3.9–7.5 m; SL4 picks up the eaves at one offset; TV4 post 2/8; SL5 platform 8/8. A
centre ray cannot certify a body: two of ten obstructions are invisible at the centre.

**Routes (capsule r 0.4 m, body 1.8 m, swept in a straight line A→B at 3/5/7/9 m; not a navmesh path, and the floor
along R-PA's line rises to 2.2 m, so these are geometry probes, not executable routes; Flight's medium humanoid has
corpulence 0.5 m).** R-PA (through the palace arch): ends clear at 5 m; first contact at 37% is a wall column beside the
arch (`palace_wall_column_02`), then the arch. R-VT (Vordakai corridor arch): blocked mid-route at 3 and 5 m, clear at 7 and 9 m.
R-SL (outside eaves → roofed floor): blocked by the hall structure at every altitude. R-TV (tavern doorway): blocked at
3 m by the 3.4 m wall top, clear at 5–9 m, i.e. over the wall. R-TR: clear. Both endpoints clear, middle obstructed:
R-PA and R-VT.

**Reload repeat.** After leaving for the tavern and reloading the throne room, TR1 (16.397, 16.397, down 19.003, render
17.806) and TR3 (all null) reproduced exactly.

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
- Survey cells: 15,498 in 13 areas (16 area-part groups). Interior/cave cells with structural overhead within 12 m:
  0–6.5% per area (throne room 6.5%, palace 2.9%, Vordakai ≤1%, caves ≤0.4%, tavern 0.3%). Most remaining interior
  cells have no ray hit within 60 m, with exceptions: 27 throne-room cells hit the truss beam above 12 m; one
  SpiderCaveIndoor cell's column meets roots (`big_roots_03`, layer 14) at 2 m; three of Old Sycamore L2's five in-band
  "structural" hits are ambient critters (S `survey-rates.txt`). The grid keeps one walkable node per 2–4 m × 1.5 m bin,
  so these are sampled-location claims under the loaded story state.
- Inventory (all, not physically validated): 517 area blueprints, 510 enterable; 620 part references in enterable
  areas: 371 indoor references (296 explicit `IndoorType`, 75 implied by one light scene) = **352 distinct indoor part
  GUIDs over 267 named indoor static scenes** (9 references name no static scene); 249 outdoor references (247 parts)
  over 95 static scenes. 9 test-like areas and ~20 FW/variant areas are included in those counts.

**Decisions on the sample.** Best automatic method (capsule column): 29/31 raw, 27/29 on the points whose labels do
not lean on it; a layer-filtered version is expected to remove the 2 camera-helper errors but was not measured.
Misleading hits: 2 (camera helpers). Missed known cover by the original probes: 6/10 in-range obstructions. Unknown:
the vertical limit of every interior point (25 of 31 points lie in indoor-classified parts; none has a ceiling to
measure).

**Authoring job (bounded, not extrapolated).**
- *Templates:* 2–3 suffice for the sample — "open-top room set" (palace, tomb, tavern, throne room), "open-top cave"
  (Old Sycamore, SpiderCave, Vordakai L2) and "outdoor" (sky + live checks).
- *Per-area defaults:* one vertical limit per indoor configuration key — at most **352** part GUIDs or **267** named
  static scenes, depending on which key the implementation uses (shared scenes and the 9 blank references need a
  decision). LOS wall tops are *candidate* seeds only: 6 of 7 sampled interior areas had a blocker near the samples, but
  the harness selected blockers by bounding circle, and the set includes a top 2.0 m below OS2's floor and one 21.8 m
  above OS3's; seeds must be filtered to the room's own walls and checked against reviewed limits before use. The
  survey tool measured 13 areas in about 3 minutes of game time, so an automated pass over all 510 areas is a few lab
  slots; human review with plan stills is an assumption of ~1–2 min per scene (≈4–9 h).
- *Local exceptions:* none needed in the sample if live capsule checks run (all 10 in-range obstructions detected);
  helper colliders need a layer/collider filter, and colliders like `Black_Plane` that are both helper-named and real
  need a per-scene override (1 in 8 sampled areas).
- *Bespoke mapping:* classification exceptions (open courtyards inside indoor parts; mixed parts) — 2 found in 8 areas.
- Assumption labels: the 6/7 seed rate, the per-scene review time and the exception rate are sample rates, not
  inventory-backed extrapolations.

## 5 · Recommendation

| Option | Verdict |
|---|---|
| Direct metadata | Not available: no authored ceiling exists. The indoor class is a useful regime switch only. |
| Live collision queries alone | Rejected as an authority for interiors: they declare open-top rooms "clear to 60 m" (no ceiling exists), and upward rays miss single-sided cover (SL2, VT6). A capsule overlap/sweep is the best candidate for *local obstacles* inside the band (29/31 raw, partly self-graded; filtered accuracy not yet measured). |
| Offline derivation | Useful as the seed: wall-top heights per part and a helper/overhead census per scene; cannot supply a ceiling that was never modelled. |
| Authored defaults with exceptions | Needed for every indoor/cave part; cheap per part. |
| **Hybrid (recommended)** | (1) Regime from the game's own class: outdoor parts use the sky; indoor parts use a per-part **authored vertical limit**, seeded offline from LOS wall tops and reviewed; a part without a reviewed value is *unknown* and keeps flight at its conservative default (the charter: missing data is not evidence of flyability). (2) Live **capsule overlap at the target height and capsule sweep along the executed route**, with the creature's own radius and height, excluding camera/helper layers (4, 22, 18) and units/critters, for arches, lintels, chandeliers, posts and roofs (single-sided included) — to be prototyped and validated on held-out labelled points with every overlap retained. (3) A **re-basing guard** that reproduces the engine's own geometry: `Move`'s cast from 2 m above each shifted position plus its 0.4 m sphere cast, and `ForcePlaceAboveGround`'s cast from 1 m above (with its +5…+95 m retries); any placement-mask surface it finds between the floor and that height refuses or restricts the order. |

**Preview and execution share one decision.** A single pure function in `Core` (`AirspaceDecision(regimeLimit,
columnClearTo, sweepFirstHit, rebaseSurface, creatureHeight, radius) → allowed max altitude / refusal reason`), fed by
one native adapter that takes the measurements. The aim preview calls it for its quote and label; the click re-runs the
same measurements and the same function before committing, exactly as the route re-check at the click does today, and
refuses on any change.

**One follow-up experiment (pass condition).** Confirm the re-basing hazard natively, Flight + harness only, recording
the flyer's Y and the collider its placement selects: at TR2 (chandelier, fixture area) take off and hold at 9 m; at
VT6 (Vordakai L2 plane) hold at 5 m, then move 2 m horizontally under the plane; at SL1 (open sky) the same 9 m hold and
2 m move as control. *Pass (hazard absent):* entity Y − true floor equals the requested altitude ±0.05 m throughout, at
all three. *Fail (hazard present):* TR2 or VT6 shows the unit re-based onto the measured surface (+7.65 / +6.04) while
the control passes — the guard in (3) is then mandatory before any indoor flight.

## 6 · Audit

- **Revisions.** Baseline `8954315856c8cd67a7ffeef1c8cc4872a1e0bf5a`. Diagnostic harness commits on this branch:
  `76044dbd44fd6fcf7c996ac9b9ae74df7fec5398` (survey), `8b7f31509649af20d19aedcebe93ca731707aed9` (points). Product DLL in
  both: `1b066e5122d5a827…` (= 0.1.1 release; no product change). Harness: `1204997115ab…` (S), `0cdf073253cf…` (P).
- **Tests.** `scripts/Build.ps1` passed on both commits. `scripts/Test.ps1` on `8b7f315` (clean tree): **Gate passed**
  — offline 320/320, build inputs 7/7, runtime-lab self-tests 78/78 (gate log kept locally). Not run separately on
  `76044db` (its diff is a strict subset of `8b7f315`'s harness/launcher changes).
- **Instrument notes.** `RenderProbe`'s `aboveReference` field uses a wrong reference (0.5 for up, floor+60 for down);
  all reported render heights are recomputed as `y − floorY`. The downward sweep reports the *top* of the first surface
  above the floor (scored "wrong height" where it differs from the underside). Render probes are 4° cones, not rays.
- **Native runs** (isolated copy, neutral reservation, Flight + harness only, fixture `FLIGHT_FIXTURE_NO_MODS_SEED`
  `964da49c…`, no save written):
  - `20261211T064032Z-r01-ceiling-survey` — passed; owner state unchanged; lock and reservation released; exit 0.
  - `20261211T065017Z-r01-ceiling-points` — **failed** at game start (Steam init `DllNotFoundException: steam_api64`
    although the DLL was present); no harness result; restored cleanly, released. Treated as transient, not
    root-caused. The Sprint 06 session saw the same startup failure on one of its own runs (08:26Z), and that run
    also passed on retry, so this is an intermittent fault of the test copy and not caused by the research harness.
  - `20261211T065053Z-r01-ceiling-points` — passed; owner state unchanged; released; exit 0.
  - Lane shared with the Sprint 06 session by agreement ("go"/"released" per slot).
- **Untested.** A flyer actually re-based (follow-up); stacked storeys (none found); the palace throne room proper; the
  exact tavern doorway centre; Old Sycamore's cross timbers in OS2; dynamic-scene variants under real story state; areas
  beyond the 13 loaded; non-humanoid sizes.
- **Review.** One independent read-only Codex review ([`codex-review.md`](../evidence/r01/codex-review.md)): 3 high, 3 medium, 1 low findings; every factual
  point was rechecked against the raw data and confirmed, and the report was corrected — capsule accuracy is now
  stated as self-graded and unvalidated after filtering; the guard reproduces `Move` (+2 m, shifted position) and the
  placement retries; routes are labelled straight-line geometry probes; the "nothing within 60 m" sentence, the
  denominators (352 part GUIDs / 267 scenes / 25 indoor points) and the LOS-seed claim were corrected; the follow-up now
  includes horizontal movement at VT6. No finding changed the direction of the recommendation; two (capsule validation,
  guard geometry) narrow what it may claim.
- **Lab state.** After each run: Flight lock and the neutral reservation released, copy Mods empty and loader settings
  restored; other worktrees and sprint branches untouched.
- **Private.** Decompiled sources, raw run evidence (JSON captures, full-size stills, logs, inventories) and the
  fixture save stay local to the lab and are not committed.

---

## 7 · Stills

Reduced from the native runs (960 px JPEG). Magenta is the render probe's clear colour: **magenta means nothing was
rendered in that direction**, so an all-magenta "up" still is an open top. "Up" stills look straight up from 2 m above the
floor; "game" stills use the ordinary camera; plan stills render the area straight down from above.

| Still | Shows |
|---|---|
| [P-PA1-up](../evidence/r01/stills/P-PA1-up.jpg), [P-PA2-up](../evidence/r01/stills/P-PA2-up.jpg) | Palace courtyard and side chamber: nothing overhead |
| [P-PA3-up](../evidence/r01/stills/P-PA3-up.jpg) | Palace doorway: the arch, then open |
| [P-PA1-game](../evidence/r01/stills/P-PA1-game.jpg) | PA1 in the game camera (the "hall" is a colonnaded courtyard) |
| [S-plan-IrovettiPalace-0](../evidence/r01/stills/S-plan-IrovettiPalace-0.jpg) | Palace from above: every floor visible, no roof |
| [P-OS1-up](../evidence/r01/stills/P-OS1-up.jpg), [P-OS2-up](../evidence/r01/stills/P-OS2-up.jpg) | Old Sycamore cavern and tunnel: no cave roof |
| [P-OS4-up](../evidence/r01/stills/P-OS4-up.jpg) | Under `CameraBlock (6)`: nothing rendered (the collider is invisible) |
| [P-OS1-game](../evidence/r01/stills/P-OS1-game.jpg), [S-plan-OldSycamoreDungeon_FirstLevel-0](../evidence/r01/stills/S-plan-OldSycamoreDungeon_FirstLevel-0.jpg) | Old Sycamore in the game camera and from above |
| [P-VT6-up](../evidence/r01/stills/P-VT6-up.jpg), [P-VT6-game](../evidence/r01/stills/P-VT6-game.jpg) | Vordakai L2 overhang |
| [S-plan-VordakaiTombLevel1-0](../evidence/r01/stills/S-plan-VordakaiTombLevel1-0.jpg) | Vordakai L1 from above |
| [P-SL2-up](../evidence/r01/stills/P-SL2-up.jpg), [P-SL2-game](../evidence/r01/stills/P-SL2-game.jpg) | Under the Stag Lord hall: walls and beams render, the single-sided roof does not |
| [S-plan-StagLordFort-0](../evidence/r01/stills/S-plan-StagLordFort-0.jpg) | Stag Lord fort from above: the roofs are seen from this side |
| [P-TV1-up](../evidence/r01/stills/P-TV1-up.jpg), [P-TV1-game](../evidence/r01/stills/P-TV1-game.jpg), [S-plan-CapitalTavern_Indoor-0](../evidence/r01/stills/S-plan-CapitalTavern_Indoor-0.jpg) | Tavern: open top, 3.4 m walls |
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
`<lab>\evidence\native\<runId>\`: `r01-environment.json`, `r01-inventory.json`, `r01-survey-<area>.json`,
`r01-plan-*.png`, `r01-points.json`, `r01-<id>-{up,level,game}.png`, `runtime-result.json`, `run-summary.json`.

Offline analysis (Python 3, standard library only) reproduces the committed data files from a run folder:

```powershell
python -I tools/research/r01/analyze_survey.py <survey-run-dir> survey-summary.json   # per area/part class counts
python -I tools/research/r01/near.py <survey-run-dir> <Area> <x> <z> <radius>          # grid cells near a point
python -I tools/research/r01/make_samples.py <points-run-dir> samples.csv interpretations.json
python -I tools/research/r01/score.py <points-run-dir> interpretations.json              # per-method scoring
```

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
| A4 | `RecastGraph.walkableHeight` (navmesh bake) | area graph | metres | 3 in all 13 surveyed areas (S-RUN `navGraphs`) | navmesh bake only (Voxelize) | No. A bake-time lower bound of 3 m over baked geometry; says nothing above 3 m |
| A5 | `GridGraph` (second graph, `nodeSize` 0.5, `maxSlope` 90) | area | — | present in every surveyed area | pathfinding | No height data |
| A6 | `AbilityCustomFly.MaxHeight` | ability | metres above ground | 1 blueprint: `FlyTest` (`cdcf060b…`), 15 m | `Deliver` sets `FlyHeight = curve × MaxHeight`, no overhead test | Native flight ignores ceilings; only a test ability uses it |
| A7 | `BlueprintArea` fields, `BlueprintAreaPart` components | area | — | components are scripting triggers (`ActivateTrigger` 561, `SummonPoolTrigger` 243, …); no height-bearing field | — | No |
| A8 | `CameraRig.ClampByLevelBounds`, `CameraZoom` | camera | — | — | camera position/zoom | Camera bound only |
| A9 | Weather `LocationWeatherData` / `WeatherSystemRainProfile` (rain-occlusion raycasts down from bounds top) | weather | — | — | rain particles | Indoors weather is switched off by class (A1), so the game never tests cover indoors |
| A10 | Scene helper colliders (found by the probes): `CameraBlock (n)`, `CameraPlane`, `Cube` on layer 4 `Water`; `corner_tower_camera_collider*` layer 4; `Black_Plane` on layer 0 | scene | world | e.g. `CameraBlock (6)` 1.2–5 m over Old Sycamore floor; `Black_Plane` ~6 m over Vordakai L2 floor | camera (layer 4 is in the camera rig's mask 4194576 = layers 4, 8, 22) / visual occluders | No. Camera and visual helpers; misleading to a stand-alone overhead probe |
| A11 | Structural meshes with collision overhead | scene | world | `restov_throne_room` ~16.4 m over the throne aisle; palace/Vordakai arches 4.8–5.0 m; Stag Lord hall roof `main_terem4` 6–16 m; watch-tower platforms ~4 m; chandeliers `luster_*` ~7.5 m | physics (placement mask includes layer 0) | Yes where present, but sparse: the surveyed interiors have no roof over most floor |

Unused but potentially useful: A3 (wall-blocker tops per room), A1 (default selection), A11 structural overhead meshes
where they exist.

Negative-finding limits: assemblies fully searched by name (`ceil|roof|indoor|outdoor|height`) and by every physics
query call site (44 files); blueprint fields read through the runtime inventory of all 517 `BlueprintArea`s (627
parts) and every `BlueprintAbility` for `AbilityCustomFly`. Scene contents were inspected only for the 13 loaded areas
(by collision, rendering and inactive-collider enumeration). Not inspected: asset bundles offline (no Unity asset
tool on DATA), editor-only data stripped from the build, scenes not loaded.
