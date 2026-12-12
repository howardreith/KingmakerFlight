"""Classify the dormant (inactive or disabled) geometry of one r01-ceiling-survey run and measure how much of each area's
sampled floor lies under a dormant lighting-setup surface.

Usage: python -I dormant_tables.py <survey-run-dir> <out-dir>

Needs the survey made by the corrected harness (r01-dormant-<area>.json beside every r01-survey-<area>.json); fails
otherwise. Before any table is written the dormant evidence is reconciled with the survey grid: the dormant file must name
its area and its cell count, carry its census, and list every object the grid counted. The grid's dormantInBand column
is the harness's own per-cell count of dormant objects over the column; the listed objects must reproduce it cell by
cell, object by object and in total, so an object missing from the file (or a count changed) is refused, never a
silently smaller coverage figure.

Writes dormant-objects.txt (per area: the candidate surfaces and the other dormant classes) and dormant-coverage.txt
(per area and local-map part: sampled cells under a lighting-setup box, under a flat plane, and under a flat or
ceiling-named candidate, and the candidates' underside height above the floor).

Boxes are conservative: each object is its shape's world axis-aligned box (verified by positive controls in the run), so
a cell "under" a candidate lies under the candidate's box, not necessarily under its mesh. Absence is exact for the
sampled cells; presence is a candidate until the surface itself is tested. Underside heights are given only over cells
whose floor came from the placement-mask collider; cells on the navmesh fallback (recorded, or possible in runs that
predate the record) are counted for coverage but excluded from the heights.
"""
import os
import re
import sys
from collections import Counter, defaultdict

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import check_passed, fail_if, grid_floor_sources, class_witnesses, part_classes, load_json, r01_record, survey_areas  # noqa: E402

RADIUS = 0.4
LOW, BAND = 0.5, 12.0
# Lighting-bake helpers that Owlcat leaves in the scenes, disabled: fake rooms, ceilings and light blockers.
LIGHTING_RE = re.compile(r"FakeObjects|FakeRooms|LightStatic|LIGHT_SETUP|LightmapSetup|/Ceilings?/|^Ceiling", re.I)


def classify(o):
    layer = int(o["layer"].split(":")[0])
    path = o.get("path") or ""
    if o["kind"] == "SkinnedMeshRenderer" or layer == 9:
        return "unit or creature"
    if layer == 16:
        return "decal or selection volume (layer 16)"
    if "Rain" in o["name"] or "Weather" in path:
        return "weather"
    if layer == 4 or "camera" in o["name"].lower():
        return "camera helper (layer 4)"
    if layer == 10:
        return "interactive object (layer 10)"
    if LIGHTING_RE.search(path) or LIGHTING_RE.search(o["name"]):
        return "lighting-setup surface"
    return "other scene geometry"


CONTROLS = {"KF-R01-dormant-inactive-box": (5.0, 5.2), "KF-R01-dormant-disabled-box": (6.0, 6.2), "KF-R01-dormant-inactive-quad": (7.0, 7.0)}


def control_problems(result, r01):
    """The run's dormant positive controls, checked in detail (not just their passed flag)."""
    problems = []
    if not check_passed(result, "r01: dormant-geometry positive controls found"):
        problems.append("dormant positive-control check missing or failed")
    ctrl = r01.get("dormantControls") or {}
    floor = ctrl.get("floorY")
    found = {f.get("name"): f for f in ctrl.get("found") or []}
    for name, (lo, hi) in CONTROLS.items():
        f = found.get(name)
        if f is None or floor is None:
            problems.append("control %s not recorded" % name)
            continue
        if abs(f["worldY"][0] - floor - lo) > 0.05 or abs(f["worldY"][1] - floor - hi) > 0.05:
            problems.append("control %s at %s, expected floor+%s..%s" % (name, f["worldY"], lo, hi))
    if not ctrl.get("removed"):
        problems.append("controls not confirmed removed")
    return problems


CEILING_NAMED_RE = re.compile(r"ceiling", re.I)
CENSUS_KEYS = ("dormantColliders", "dormantRenderers", "measured", "unmeasuredByKind")
OBJECT_KEYS = ("name", "path", "kind", "layer", "cells", "worldY", "worldMin", "worldMax", "undersideAboveFloor", "inactiveObject")
SUBSTANTIAL = 0.5   # a part "has" a candidate when at least half its sampled cells lie under one
EPS = 0.003         # rounding allowance: coordinates are stored to the millimetre


def in_band(o, x, z, floor, e):
    """The harness's own test (DormantInColumn): box within 0.4 m of the column, from floor + 0.3 to floor + 12 m; e widens
    (positive) or narrows (negative) it by the rounding allowance."""
    mn, mx = o["worldMin"], o["worldMax"]
    return (x + RADIUS + e >= mn[0] and x - RADIUS - e <= mx[0] and z + RADIUS + e >= mn[2] and z - RADIUS - e <= mx[2]
            and mx[1] >= floor + 0.3 - e and mn[1] <= floor + 12 + e)


def reconcile(area, a, d, g):
    """Problems that make the dormant file unusable as evidence for this area's grid."""
    problems = []
    grid = g.get("grid") or []
    if d.get("area") != area:
        problems.append("%s: dormant file names area %r" % (area, d.get("area")))
    if g.get("area") not in (None, area):
        problems.append("%s: survey file names area %r" % (area, g.get("area")))
    if d.get("cells") != len(grid) or len(grid) != a.get("gridSamples"):
        problems.append("%s: dormant file %s cells, grid %d rows, record %s samples" % (area, d.get("cells"), len(grid), a.get("gridSamples")))
    census = d.get("census")
    if not isinstance(census, dict) or any(k not in census for k in CENSUS_KEYS):
        problems.append("%s: dormant census missing or incomplete" % area)
    if "objects" not in d or not isinstance(d["objects"], list):
        return problems + ["%s: dormant object list missing" % area]
    if len((g.get("gridColumns") or "").split(",")) < 16 or any(len(r) < 16 for r in grid):
        return problems + ["%s: grid has no dormant columns (survey predates the dormant measurement)" % area]
    objs = d["objects"]
    for i, o in enumerate(objs):
        absent = [k for k in OBJECT_KEYS if k not in o]
        if absent:
            problems.append("%s: object %d (%s) lacks %s" % (area, i, o.get("path"), absent))
        elif (abs(o["worldY"][0] - o["worldMin"][1]) > EPS or abs(o["worldY"][1] - o["worldMax"][1]) > EPS
              or any(o["worldMin"][k] > o["worldMax"][k] for k in range(3))):
            # worldY is a copy of the box's vertical extent; a contradiction means the record was altered.
            problems.append("%s: object %d (%s) has worldY %s against box %s..%s" % (area, i, o["path"], o["worldY"], o["worldMin"], o["worldMax"]))
    if problems:
        return problems
    if "objectsListed" in d and d["objectsListed"] != len(objs):
        problems.append("%s: %d objects listed, file says %s" % (area, len(objs), d["objectsListed"]))
    grid_total = sum(r[14] for r in grid)
    if any(x is not None and x != grid_total for x in (g.get("gridDormantIntersections"), a.get("gridDormantIntersections"))):
        problems.append("%s: grid counts %d dormant intersections, survey file says %s, runtime record says %s"
                        % (area, grid_total, g.get("gridDormantIntersections"), a.get("gridDormantIntersections")))
    listed_total = sum(o["cells"] for o in objs)
    if listed_total != grid_total or d.get("cellIntersections", grid_total) != grid_total:
        problems.append("%s: listed objects account for %d cell intersections, the grid counted %d (file total %s): object evidence missing or altered"
                        % (area, listed_total, grid_total, d.get("cellIntersections")))
    per_object, per_object_strict = [0] * len(objs), [0] * len(objs)
    bad_rows = 0
    for r in grid:
        x, z, floor = r[0], r[1], r[3]
        loose = [i for i, o in enumerate(objs) if in_band(o, x, z, floor, EPS)]
        strict = [i for i in loose if in_band(objs[i], x, z, floor, -EPS)]
        if not len(strict) <= r[14] <= len(loose):
            bad_rows += 1
        for i in loose:
            per_object[i] += 1
        for i in strict:
            per_object_strict[i] += 1
    if bad_rows:
        problems.append("%s: %d grid cells count dormant objects the file does not list" % (area, bad_rows))
    wrong = [o["path"] for o, lo, hi in zip(objs, per_object_strict, per_object) if not max(1, lo) <= o["cells"] <= hi]
    if wrong:
        problems.append("%s: %d objects claim a cell count their box does not give: %s" % (area, len(wrong), wrong[:3]))
    return problems


def main(run, out_dir):
    result, r01 = r01_record(run)
    areas, problems = survey_areas(run)
    witnesses = class_witnesses(run)
    problems += control_problems(result, r01)
    objects_lines, coverage_lines = [], []
    coverage_lines.append("area | part | indoor | cells | under a lighting-setup box (sample within 0.4 m / centre inside) | under a flat plane | under a flat or ceiling-named candidate"
                          " | navmesh-floor cells (no height) | flat-or-named underside above floor: min / median / max | candidate objects")
    totals = Counter()
    part_rows = []
    for a in areas:
        area = a.get("area")
        dpath = os.path.join(run, "r01-dormant-%s.json" % area)
        gpath = os.path.join(run, "r01-survey-%s.json" % area)
        if not os.path.exists(dpath) or not os.path.exists(gpath):
            problems.append("%s: dormant or survey file missing" % area)
            continue
        d, g = load_json(dpath), load_json(gpath)
        rec = reconcile(area, a, d, g)
        try:
            sources = grid_floor_sources(a, g)
        except ValueError as e:
            rec.append("%s: %s" % (area, e))
        if rec:
            problems += rec
            continue
        objs = d["objects"]
        classes = defaultdict(list)
        for o in objs:
            classes[classify(o)].append(o)
        census = d["census"]
        objects_lines.append("== %s: %d dormant colliders, %d dormant renderers, %d measured, %d over sampled columns (%d cell intersections, reconciled with the grid); unmeasured kinds %s; Ceiling markers %d"
                             % (area, census["dormantColliders"], census["dormantRenderers"], census["measured"], len(objs), sum(o["cells"] for o in objs),
                                census["unmeasuredByKind"], len(d.get("ceilingMarkers", []))))
        for cls in sorted(classes, key=lambda c: (c != "lighting-setup surface", c)):
            items = classes[cls]
            objects_lines.append("  %s: %d objects" % (cls, len(items)))
            if cls in ("lighting-setup surface", "other scene geometry"):
                for o in sorted(items, key=lambda o: -o["cells"])[:25]:
                    flat = o["worldMax"][1] - o["worldMin"][1] < 0.05
                    kind = "flat" if flat else "ceiling-named, not flat" if cls == "lighting-setup surface" and CEILING_NAMED_RE.search(o["path"]) else ""
                    objects_lines.append("    %4d cells  underside %s..%s m  %s  %s  %s  %s%s" % (
                        o["cells"], o["undersideAboveFloor"][0], o["undersideAboveFloor"][1], o["kind"], o["layer"],
                        "inactive object" if o["inactiveObject"] else "component disabled", o["path"], "  (%s)" % kind if kind else ""))
        cands = list(classes["lighting-setup surface"])
        is_flat = {id(o): o["worldMax"][1] - o["worldMin"][1] < 0.05 for o in cands}   # flat: the box's own thickness
        is_named = {id(o): bool(CEILING_NAMED_RE.search(o["path"])) for o in cands}
        try:
            indoor = part_classes(a, g, witnesses)
        except ValueError as e:
            problems.append("%s: %s" % (area, e))
            continue
        parts = defaultdict(list)
        for row, source in zip(g["grid"], sources):
            x, z, floor, part = row[0], row[1], row[3], row[4]
            lows, seeds, centre, flat = [], [], False, False
            for o in cands:
                mn, mx = o["worldMin"], o["worldMax"]
                if x + RADIUS < mn[0] or x - RADIUS > mx[0] or z + RADIUS < mn[2] or z - RADIUS > mx[2]:
                    continue
                under = mn[1] - floor
                if LOW <= under <= BAND:
                    lows.append((under, o["path"]))
                    centre = centre or (mn[0] <= x <= mx[0] and mn[2] <= z <= mx[2])
                    flat = flat or is_flat[id(o)]
                    if is_flat[id(o)] or is_named[id(o)]:
                        seeds.append(under)
            parts[part].append({"any": min(lows) if lows else None, "centre": centre, "flat": flat, "seed": min(seeds) if seeds else None, "source": source})
        for part, vals in sorted(parts.items(), key=lambda kv: str(kv[0])):
            n = len(vals)
            n_any = sum(1 for v in vals if v["any"])
            n_centre = sum(1 for v in vals if v["centre"])
            n_flat = sum(1 for v in vals if v["flat"])
            n_seed = sum(1 for v in vals if v["seed"] is not None)
            n_nav = sum(1 for v in vals if v["source"] != "mask")
            heights = sorted(round(v["seed"], 3) for v in vals if v["seed"] is not None and v["source"] == "mask")
            names = Counter(v["any"][1] for v in vals if v["any"]).most_common(3)
            totals["cells"] += n
            totals["covered"] += n_any
            totals["navFloor"] += n_nav
            if indoor.get(part):
                totals["indoorCells"] += n
                totals["indoorCovered"] += n_any
                totals["indoorCentre"] += n_centre
                totals["indoorFlat"] += n_flat
                totals["indoorSeed"] += n_seed
                part_rows.append((area, part, n, n_flat, n_seed, n_any))
            coverage_lines.append("%s | %s | %s | %d | %d (%.1f%%) / %d | %d (%.1f%%) | %d (%.1f%%) | %d | %s | %s" % (
                area, part, indoor.get(part), n, n_any, 100.0 * n_any / n, n_centre, n_flat, 100.0 * n_flat / n, n_seed, 100.0 * n_seed / n, n_nav,
                "%.2f / %.2f / %.2f" % (heights[0], heights[len(heights) // 2], heights[-1]) if heights else "-",
                "; ".join("%s (%d)" % (nm.split("/")[-1], c) for nm, c in names) or "-"))
    fail_if(problems, "dormant tables %s" % os.path.basename(run.rstrip("/\\")))
    ic = max(1, totals["indoorCells"])
    flat_parts = [p for p in part_rows if p[3] >= SUBSTANTIAL * p[2]]
    seed_parts = [p for p in part_rows if p[4] >= SUBSTANTIAL * p[2]]
    coverage_lines.append("TOTAL | all | - | %d | %d | | | %d | | all cells; navmesh-floor cells counted for coverage, excluded from heights" % (
        totals["cells"], totals["covered"], totals["navFloor"]))
    coverage_lines.append("INDOOR | %d parts | True | %d | %d (%.1f%%) / %d | %d (%.1f%%) | %d (%.1f%%) | | | lighting-setup box = any lighting object, incl. non-flat cubes, walls and lamps" % (
        len(part_rows), totals["indoorCells"], totals["indoorCovered"], 100.0 * totals["indoorCovered"] / ic, totals["indoorCentre"],
        totals["indoorFlat"], 100.0 * totals["indoorFlat"] / ic, totals["indoorSeed"], 100.0 * totals["indoorSeed"] / ic))
    coverage_lines.append("PARTS | indoor parts %d; with a flat candidate over >= %d%% of cells: %d (%s); with a flat or ceiling-named candidate: %d (%s)" % (
        len(part_rows), int(SUBSTANTIAL * 100), len(flat_parts), ", ".join("%s/%s" % (p[0], p[1]) for p in flat_parts),
        len(seed_parts), ", ".join("%s/%s" % (p[0], p[1]) for p in seed_parts)))
    os.makedirs(out_dir, exist_ok=True)
    for name, lines in (("dormant-objects.txt", objects_lines), ("dormant-coverage.txt", coverage_lines)):
        with open(os.path.join(out_dir, name), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")
    print("\n".join(coverage_lines))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
