"""Summarize r01-ceiling-survey grids per area and per local-map part.

Usage: python -I analyze_survey.py <evidence-run-dir> [<out.json>]
Columns (see gridColumns in each file): x,z,navY,floorY,part,probeA,probeB,probeBName,downFirstAboveY,downFirstName,
insideCount,columnClearTo,columnBlockName,stackedUpFacing
"""
import glob
import json
import os
import sys
from collections import Counter, defaultdict


def cls(row):
    x, z, navY, floorY, part, a, b, bName, down, downName, inside, clear, blockName, stacked = row
    up = b is not None
    dn = down is not None
    if not up and not dn:
        return "no-hit-either-way"
    if up and dn:
        return "hit-up-and-down"
    if dn and not up:
        return "down-only (upward ray missed)"
    return "up-only"


def main(run, out=None):
    summary = {}
    for path in sorted(glob.glob(os.path.join(run, "r01-survey-*.json"))):
        d = json.load(open(path, encoding="utf-8-sig"))
        names = d.get("names", [])
        grid = d.get("grid", [])
        area = d["area"]
        parts = defaultdict(list)
        for row in grid:
            parts[row[4]].append(row)
        lmas = {l["part"]: l for l in d.get("localMapAreas", [])}
        area_out = {"group": d.get("group"), "samples": len(grid), "cell": d.get("cell"), "walkableNodes": d.get("walkableNodes"), "parts": {}}
        for part, rows in parts.items():
            c = Counter(cls(r) for r in rows)
            ab_diff = sum(1 for r in rows if (r[5] is None) != (r[6] is None) or (r[5] is not None and r[6] is not None and abs(r[5] - r[6]) > 0.05))
            clear = Counter(r[11] for r in rows)
            heights = sorted(r[8] - r[3] for r in rows if r[8] is not None)
            bh = sorted(r[6] for r in rows if r[6] is not None)
            top_names = Counter(names[r[7]] for r in rows if r[7] is not None).most_common(6)
            top_down = Counter(names[r[9]] for r in rows if r[9] is not None).most_common(6)
            top_block = Counter(names[r[12]] for r in rows if r[12] is not None).most_common(6)
            pct = lambda v: round(v[len(v) // 2], 2) if v else None
            area_out["parts"][str(part)] = {
                "indoor": lmas.get(part, {}).get("indoor"), "indoorType": lmas.get(part, {}).get("indoorType"),
                "boundsY": [lmas.get(part, {}).get("boundsMin", [None, None])[1], lmas.get(part, {}).get("boundsMax", [None, None])[1]],
                "n": len(rows), "classes": dict(c), "probeAvsBdiffer": ab_diff,
                "insideOrigin": sum(1 for r in rows if r[10]), "stacked": sum(1 for r in rows if r[13]),
                "columnClearTo": {str(k): v for k, v in sorted(clear.items(), key=lambda kv: (kv[0] is None, kv[0] or 0))},
                "probeBMedian": pct(bh), "probeBMin": bh[0] if bh else None, "downAboveFloorMedian": pct(heights),
                "probeBTop": top_names, "downTop": top_down, "columnBlockTop": top_block,
            }
        summary[area] = area_out
    text = json.dumps(summary, indent=1)
    if out:
        open(out, "w", encoding="utf-8").write(text)
    print(text)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
