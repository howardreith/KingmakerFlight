"""Classify the dormant (inactive or disabled) geometry of one r01-ceiling-survey run and measure how much of each area's
sampled floor lies under a dormant lighting-setup surface.

Usage: python -I dormant_tables.py <survey-run-dir> <out-dir>

Needs the survey made by the corrected harness (r01-dormant-<area>.json beside every r01-survey-<area>.json); fails
otherwise. Writes dormant-objects.txt (per area: the candidate surfaces and the other dormant classes) and
dormant-coverage.txt (per area and local-map part: sampled cells under a candidate, and the candidate's underside height
above the floor).

Boxes are conservative: each object is its shape's world axis-aligned box (verified by positive controls in the run), so
a cell "under" a candidate lies under the candidate's box, not necessarily under its mesh. Absence is exact for the
sampled cells; presence is a candidate until the surface itself is tested.
"""
import os
import re
import sys
from collections import Counter, defaultdict

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import fail_if, load_json, r01_record  # noqa: E402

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


def main(run, out_dir):
    _, r01 = r01_record(run)
    problems, objects_lines, coverage_lines = [], [], []
    coverage_lines.append("area | part | indoor | cells | under a lighting-setup surface (box) | underside above floor: min / median / max | candidate objects")
    totals = Counter()
    for a in r01.get("surveyed", []):
        area = a.get("area")
        dpath = os.path.join(run, "r01-dormant-%s.json" % area)
        gpath = os.path.join(run, "r01-survey-%s.json" % area)
        if not os.path.exists(dpath) or not os.path.exists(gpath):
            problems.append("%s: dormant or survey file missing" % area)
            continue
        d, g = load_json(dpath), load_json(gpath)
        objs = d["objects"]
        classes = defaultdict(list)
        for o in objs:
            classes[classify(o)].append(o)
        census = d.get("census", {})
        objects_lines.append("== %s: %d dormant colliders, %d dormant renderers, %d measured, %d over sampled columns; unmeasured kinds %s; Ceiling markers %d"
                             % (area, census.get("dormantColliders", 0), census.get("dormantRenderers", 0), census.get("measured", 0), len(objs),
                                census.get("unmeasuredByKind"), len(d.get("ceilingMarkers", []))))
        for cls in sorted(classes, key=lambda c: (c != "lighting-setup surface", c)):
            items = classes[cls]
            objects_lines.append("  %s: %d objects" % (cls, len(items)))
            if cls in ("lighting-setup surface", "other scene geometry"):
                for o in sorted(items, key=lambda o: -o["cells"])[:25]:
                    flat = abs(o["worldY"][1] - o["worldY"][0]) < 0.05
                    objects_lines.append("    %4d cells  underside %s..%s m  %s  %s  %s  %s%s" % (
                        o["cells"], o["undersideAboveFloor"][0], o["undersideAboveFloor"][1], o["kind"], o["layer"],
                        "inactive object" if o["inactiveObject"] else "component disabled", o["path"], "  (flat)" if flat else ""))
        cands = [o for o in classes["lighting-setup surface"]]
        indoor = {l["part"]: l.get("indoor") for l in g.get("localMapAreas", [])}
        parts = defaultdict(list)
        for row in g["grid"]:
            x, z, floor, part = row[0], row[1], row[3], row[4]
            lows = []
            for o in cands:
                mn, mx = o["worldMin"], o["worldMax"]
                if x + RADIUS < mn[0] or x - RADIUS > mx[0] or z + RADIUS < mn[2] or z - RADIUS > mx[2]:
                    continue
                under = mn[1] - floor
                if LOW <= under <= BAND:
                    lows.append((under, o["path"]))
            parts[part].append(min(lows) if lows else None)
        for part, vals in sorted(parts.items(), key=lambda kv: str(kv[0])):
            hits = sorted(v[0] for v in vals if v)
            names = Counter(v[1] for v in vals if v).most_common(3)
            totals["cells"] += len(vals)
            totals["covered"] += len(hits)
            if indoor.get(part):
                totals["indoorCells"] += len(vals)
                totals["indoorCovered"] += len(hits)
            coverage_lines.append("%s | %s | %s | %d | %d (%.0f%%) | %s | %s" % (
                area, part, indoor.get(part), len(vals), len(hits), 100.0 * len(hits) / len(vals),
                "%.2f / %.2f / %.2f" % (hits[0], hits[len(hits) // 2], hits[-1]) if hits else "-",
                "; ".join("%s (%d)" % (n.split("/")[-1], c) for n, c in names)))
    fail_if(problems, "dormant tables %s" % os.path.basename(run.rstrip("/\\")))
    coverage_lines.append("TOTAL | all | - | %d | %d | | indoor cells %d, of which under a candidate %d (%.0f%%)" % (
        totals["cells"], totals["covered"], totals["indoorCells"], totals["indoorCovered"], 100.0 * totals["indoorCovered"] / max(1, totals["indoorCells"])))
    os.makedirs(out_dir, exist_ok=True)
    for name, lines in (("dormant-objects.txt", objects_lines), ("dormant-coverage.txt", coverage_lines)):
        with open(os.path.join(out_dir, name), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")
    print("\n".join(coverage_lines))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
