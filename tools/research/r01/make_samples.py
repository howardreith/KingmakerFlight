"""Build samples.csv from an r01-ceiling-points run (r01-points.json + runtime-result.json).

Usage: python -I make_samples.py <points-run-dir> <out.csv> <interpretations.json>

interpretations.json maps sample id -> {"truth", "expect", "interpretation", "class", "reason"}, written by hand after
reviewing the stills. Fails (exit 1, nothing written) if the run does not validate (validate_points.py) or if any
planned point lacks a label or any label names no planned point.

Column notes: floor_y is the placement-mask surface under the point; nav_nearest_y is the height of the nearest navmesh
position, which can lie beside the point (nav_horizontal_offset_m); column_clear_to_m is the last clear tested column
height and column_first_blocked_m the first blocked one (empty = clear through 12 m). dormant_* columns read
"not measured" for runs made before the dormant-geometry correction.
"""
import csv
import os
import sys

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import fail_if, load_json, planned_points, r01_record  # noqa: E402
from validate_points import validate  # noqa: E402


def get(o, *path):
    for p in path:
        if o is None:
            return None
        o = o.get(p) if isinstance(o, dict) else None
    return o


def name(h):
    if not h:
        return ""
    return "%s [%s, %s%s]" % (h.get("name"), h.get("layer"), h.get("type"), ", trigger" if h.get("trigger") else "")


def first_blocked(clear):
    heights = [2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0, 9.0, 10.0, 11.0, 12.0]
    if clear is None:
        return heights[0]
    i = heights.index(clear)
    return heights[i + 1] if i + 1 < len(heights) else ""


def main(run, out, interp_path):
    problems, _, _, _, _, _ = validate(run)  # numerical evidence only: the stills are judged separately
    fail_if(problems, "points run (validate_points)")
    points, _, repeat, _ = planned_points()
    pts = load_json(os.path.join(run, "r01-points.json"))
    _, r01 = r01_record(run)
    reload_pts = get(r01, "reload", "points") or []
    interp = load_json(interp_path)
    fail_if(["no label for %s" % p for p in points if p not in interp] + ["label %s names no planned point" % k for k in interp if k not in points],
            "labels (%s)" % interp_path)
    run_id = os.path.basename(run.rstrip("/\\"))
    cols = ["sample_id", "target", "area", "label", "x", "z", "floor_y", "nav_nearest_y", "nav_horizontal_offset_m", "floor_minus_nav_y_m",
            "independent_expectation", "probeA_clearance_m", "probeA_overhead_y", "probeA_hit", "probeB_clearance_m", "probeB_overhead_y",
            "probeB_hit", "down_first_above_y", "down_first_above_hit", "render_up_y", "render_down_y", "column_clear_to_m",
            "column_first_blocked_m", "column_block", "placement_jump_at_9m", "los_blocker_top_above_floor_max", "offset_variation",
            "dormant_in_column", "dormant_lowest", "interpretation", "class", "evidence_id", "failure_reason"]
    rows = []
    for p in list(pts) + list(reload_pts):
        if p.get("route") or p.get("id", "").startswith("CTRL"):
            continue
        floor = p.get("floorY")
        offs = p.get("offsets") or []
        bvals = [o.get("probeB") for o in offs]
        dvals = [o.get("downFirstAboveY") for o in offs]
        var = "B hits %d/%d, down hits %d/%d" % (sum(v is not None for v in bvals), len(bvals), sum(v is not None for v in dvals), len(dvals))
        place9 = next((pl.get("jump") for pl in p.get("placementFromAltitude") or [] if pl.get("altitude") == 9), None)
        los = [b.get("topAboveFloor") for b in p.get("losBlockersWithin12m") or [] if b.get("topAboveFloor") is not None]
        i = interp.get(p["id"].replace("-reload", ""), {})
        nav = p.get("navNearest")
        dormant = p.get("dormantColumn")
        if dormant is None:
            d_count, d_low = "not measured", "not measured"
        else:
            d_count = dormant.get("inBandCount")
            low = (dormant.get("inBand") or [None])[0]
            d_low = "" if not low else "%s [%s, %s, y %s..%s]" % (low["name"], low["layer"], low["kind"], low["worldY"][0], low["worldY"][1])
        rows.append([p["id"], p.get("target"), p.get("area"), p.get("label"), p["xyz"][0], p["xyz"][2], floor, nav[1] if nav else "",
                     p.get("navHorizontalOffset"), round(floor - nav[1], 3) if nav else "",
                     i.get("expect", p.get("expectation")), p.get("probeA"), p.get("probeAOverheadY"), name(p.get("probeAHit")),
                     p.get("probeB"), p.get("probeBOverheadY"), name(p.get("probeBHit")), p.get("downFirstAboveY"), name(p.get("downFirstAbove")),
                     get(p, "renderUp", "y"), get(p, "renderDown", "y"), p.get("columnClearTo"), first_blocked(p.get("columnClearTo")),
                     name(p.get("columnBlock")), place9, max(los) if los else "", var, d_count, d_low,
                     i.get("interpretation", ""), i.get("class", ""), run_id + "#" + p["id"], i.get("reason", "")])
    expected = len(points) + len(repeat)
    fail_if([] if len(rows) == expected else ["%d rows, %d expected" % (len(rows), expected)], "samples.csv row count")
    with open(out, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(cols)
        w.writerows(rows)
    print("wrote %s (%d rows: %d points + %d repeats)" % (out, len(rows), len(points), len(repeat)))


if __name__ == "__main__":
    if len(sys.argv) != 4:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
