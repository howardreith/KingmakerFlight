"""Build samples.csv from an r01-ceiling-points run (r01-points.json + runtime-result.json).

Usage: python -I make_samples.py <points-run-dir> <out.csv> [<interpretations.json>]
interpretations.json maps sample id -> {"expect": ..., "interpretation": ..., "class": ..., "reason": ...} written by hand
after reviewing the stills; missing entries are left blank.
"""
import csv
import json
import os
import sys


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


def main(run, out, interp_path=None):
    pts = json.load(open(os.path.join(run, "r01-points.json"), encoding="utf-8-sig"))
    result = json.load(open(os.path.join(run, "runtime-result.json"), encoding="utf-8-sig"))
    r01 = next(s["r01"] for s in result["stages"] if s.get("label") == "r01")
    reload_pts = get(r01, "reload", "points") or []
    interp = json.load(open(interp_path, encoding="utf-8")) if interp_path else {}
    run_id = os.path.basename(run.rstrip("/\\"))
    cols = ["sample_id", "target", "area", "label", "x", "z", "floor_y", "floor_ambiguous", "nav_y", "independent_expectation",
            "probeA_clearance_m", "probeA_overhead_y", "probeA_hit", "probeB_clearance_m", "probeB_overhead_y", "probeB_hit",
            "down_first_above_y", "down_first_above_hit", "render_up_y", "render_down_y", "column_clear_to_m", "column_block",
            "placement_jump_at_9m", "los_blocker_top_above_floor_max", "offset_variation", "interpretation", "class", "evidence_id", "failure_reason"]
    with open(out, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(cols)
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
            i = interp.get(p["id"], {})
            nav = p.get("navNearest")
            w.writerow([p["id"], p.get("target"), p.get("area"), p.get("label"), p["xyz"][0], p["xyz"][2], floor, p.get("floorAmbiguous"), nav[1] if nav else "",
                        i.get("expect", p.get("expectation")), p.get("probeA"), p.get("probeAOverheadY"), name(p.get("probeAHit")),
                        p.get("probeB"), p.get("probeBOverheadY"), name(p.get("probeBHit")), p.get("downFirstAboveY"), name(p.get("downFirstAbove")),
                        get(p, "renderUp", "y"), get(p, "renderDown", "y"), p.get("columnClearTo"), name(p.get("columnBlock")), place9,
                        max(los) if los else "", var, i.get("interpretation", ""), i.get("class", ""), run_id + "#" + p["id"],
                        i.get("reason", "")])
    print("wrote", out)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
