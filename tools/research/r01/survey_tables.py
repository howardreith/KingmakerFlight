"""Build every survey table from one r01-ceiling-survey run and validate them against each other.

Usage: python -I survey_tables.py <survey-run-dir> <out-dir>

Writes survey-summary.json (per area and local-map part), survey-rates.txt (per area and part class),
survey-classes.txt (per area, probe outcome classes) and survey-validation.txt. Fails (exit 1, nothing written) if an
expected area is missing, unsampled, truncated or has no file, or if any cross-file total disagrees.

Grid columns: x,z,navY,floorY,part,probeA,probeB,probeBName,downFirstAboveY,downFirstName,insideCount,columnClearTo,
columnBlockName,stackedUpFacing[,dormantInBand,dormantLowestName[,floorSource]]. Heights are relative to floorY: the
placement-mask surface found from navY + 2 m, or, where that ray found nothing, navY itself (the navmesh fallback).
Runs from the third harness revision record which (floorSource "mask" or "nav"); for earlier runs a row with floorY equal
to navY is reported as a possible fallback (every fallback has that equality; a row without it took the mask floor).
Fallback rows are counted per part and area; their heights are relative to the navmesh, not to a floor collider.
columnClearTo is the last clear tested height.
"""
import json
import os
import sys
from collections import Counter, defaultdict

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import classify_name, fail_if, floor_source, load_json, survey_areas  # noqa: E402

BAND = 12.0


def main(run, out_dir):
    areas, problems = survey_areas(run)
    names_seen = set()
    summary, rates, classes = {}, [], []
    tot_rates, tot_classes = Counter(), Counter()
    floor_nav = {}
    for a in areas:
        area = a.get("area")
        path = os.path.join(run, "r01-survey-%s.json" % area)
        if not os.path.exists(path):
            problems.append("%s: survey file missing" % area)
            continue
        names_seen.add(area)
        d = load_json(path)
        grid, names = d.get("grid") or [], d.get("names") or []
        if d.get("truncated"):
            problems.append("%s: grid truncated (%s bins)" % (area, d.get("bins")))
        if len(grid) != a.get("gridSamples"):
            problems.append("%s: %d grid rows, %s recorded" % (area, len(grid), a.get("gridSamples")))
        has_dormant = len(d.get("gridColumns", "").split(",")) >= 16
        try:
            sources = [floor_source(r, d.get("gridColumns")) for r in grid]
        except ValueError as e:
            problems.append("%s: %s" % (area, e))
            continue
        recorded_source = len(d.get("gridColumns", "").split(",")) >= 17
        if recorded_source and d.get("floorFromNavmesh") != sources.count("nav"):
            problems.append("%s: %d navmesh-floor rows, record says %s" % (area, sources.count("nav"), d.get("floorFromNavmesh")))
        indoor = {l["part"]: l.get("indoor") for l in d.get("localMapAreas", [])}
        lmas = {l["part"]: l for l in d.get("localMapAreas", [])}

        def nm(i):
            return names[i] if i is not None else None

        # ---- per local-map part (summary)
        parts = defaultdict(list)
        source_of = {}
        for row, src in zip(grid, sources):
            parts[row[4]].append(row)
            source_of[id(row)] = src
        area_out = {"group": d.get("group"), "samples": len(grid), "cell": d.get("cell"), "walkableNodes": d.get("walkableNodes"),
                    "bins": d.get("bins"), "dormantGeometry": d.get("dormantGeometry"), "parts": {}}
        for part, rows in sorted(parts.items(), key=lambda kv: str(kv[0])):
            clear = Counter(r[11] for r in rows)
            area_out["parts"][str(part)] = {
                "indoor": lmas.get(part, {}).get("indoor"), "indoorType": lmas.get(part, {}).get("indoorType"), "n": len(rows),
                "probeBHits": sum(1 for r in rows if r[6] is not None), "downHits": sum(1 for r in rows if r[8] is not None),
                "insideOrigin": sum(1 for r in rows if r[10]), "stacked": sum(1 for r in rows if r[13]),
                "floorSource": dict(Counter(source_of[id(r)] for r in rows)),
                "columnClearTo": {str(k): v for k, v in sorted(clear.items(), key=lambda kv: (kv[0] is None, kv[0] or 0))},
                "probeBTop": Counter(nm(r[7]) for r in rows if r[7] is not None).most_common(6),
                "downTop": Counter(nm(r[9]) for r in rows if r[9] is not None).most_common(6),
                "columnBlockTop": Counter(nm(r[12]) for r in rows if r[12] is not None).most_common(6),
                "dormantInBandCells": sum(1 for r in rows if has_dormant and r[14]) if has_dormant else None,
                "dormantTop": Counter(nm(r[15]) for r in rows if has_dormant and r[15] is not None).most_common(6) if has_dormant else None,
            }
        summary[area] = area_out
        if sum(p["n"] for p in area_out["parts"].values()) != len(grid):
            problems.append("%s: part counts do not add up" % area)

        # ---- per part class (rates)
        for cls in (True, False, None):
            g = [r for r in grid if indoor.get(r[4]) == cls]
            if not g:
                continue
            c = Counter()
            for r in g:
                bcls, dcls = classify_name(nm(r[7])), classify_name(nm(r[9]))
                bh = r[6] if bcls == "structural" and r[6] <= BAND else None
                dh = (r[8] - r[3]) if dcls == "structural" and r[8] - r[3] <= BAND else None
                c["cells"] += 1
                if bh is not None or dh is not None:
                    c["structural"] += 1
                    if bh is None:
                        c["missedByB"] += 1
                elif "helper" in (bcls, dcls):
                    c["helperOnly"] += 1
                elif "critter" in (bcls, dcls):
                    c["critterOnly"] += 1
                if bcls == "structural" and r[6] > BAND:
                    c["bStructural12to60"] += 1
                if r[11] is None or r[11] < BAND:
                    c["columnBlocked"] += 1
                    c["columnBlockedBy_" + (classify_name(nm(r[12])) or "unnamed")] += 1
                if has_dormant and r[14]:
                    c["dormantInBand"] += 1
                if source_of[id(r)] != "mask":
                    c["navFloor"] += 1
            label = {True: "indoor", False: "outdoor", None: "unbound"}[cls]
            rates.append((area, label, c))
            tot_rates.update(c)

        # ---- probe outcome classes per area
        c = Counter()
        for r in grid:
            bcls, dcls = classify_name(nm(r[7])), classify_name(nm(r[9]))
            c["cells"] += 1
            c["B_" + (bcls or "none")] += 1
            if r[5] is not None:
                c["Ahit"] += 1
            if bcls is None and dcls is not None:
                c["downOnly_" + dcls] += 1
            if r[13]:
                c["stacked"] += 1
        classes.append((area, c))
        tot_classes.update(c)
        floor_nav[area] = {"cells": len(grid), "absOver0.3": sum(1 for r in grid if round(abs(r[3] - r[2]), 3) > 0.3),
                           "floorAboveNavOver0.3": sum(1 for r in grid if round(r[3] - r[2], 3) > 0.3),
                           "minFloorMinusNav": round(min(r[3] - r[2] for r in grid), 2) if grid else None,
                           "maxFloorMinusNav": round(max(r[3] - r[2] for r in grid), 2) if grid else None,
                           "floorSourceRecorded": recorded_source, "floorFromNavmesh": sources.count("nav"), "possibleNavmeshFallback": sources.count("possible-nav")}

    extra = sorted({f[len("r01-survey-"):-5] for f in os.listdir(run) if f.startswith("r01-survey-") and f.endswith(".json") and f != "r01-survey-manifest.json"} - names_seen)
    if extra:
        problems.append("survey files not in the expected list: %s" % extra)

    total_samples = sum(a.get("gridSamples") or 0 for a in areas)
    totals = {"recorded gridSamples": total_samples, "summary samples": sum(v["samples"] for v in summary.values()),
              "rates cells": tot_rates["cells"], "classes cells": tot_classes["cells"]}
    if len(set(totals.values())) != 1:
        problems.append("cross-file totals disagree: %s" % totals)
    for area, c in classes:
        rc = sum(x[2]["cells"] for x in rates if x[0] == area)
        if rc != c["cells"] or summary[area]["samples"] != c["cells"]:
            problems.append("%s: summary %d, rates %d, classes %d" % (area, summary[area]["samples"], rc, c["cells"]))
    fail_if(problems, "survey %s" % os.path.basename(run.rstrip("/\\")))

    os.makedirs(out_dir, exist_ok=True)
    summary_out = {"run": os.path.basename(run.rstrip("/\\")), "areas": len(summary), "cells": total_samples, "floorVsNav": floor_nav, "byArea": summary}
    with open(os.path.join(out_dir, "survey-summary.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(summary_out, f, indent=1)
        f.write("\n")

    has_dormant_any = any("dormantInBand" in c for _, _, c in rates)
    head = ["area", "part class", "cells", "structural overhead <=12 m (B or down)", "of which upward B missed", "helper-only overhead",
            "critter-only overhead", "B structural 12-60 m", "column blocked below 12 m (structural/helper/critter)",
            "floor from navmesh (recorded or possible; heights relative to the navmesh)"]
    if has_dormant_any:
        head.append("dormant geometry in column")
    lines = [" | ".join(head)]
    for area, label, c in rates + [("TOTAL", "all", tot_rates)]:
        row = [area, label, str(c["cells"]), "%d (%.1f%%)" % (c["structural"], 100.0 * c["structural"] / c["cells"]), str(c["missedByB"]),
               str(c["helperOnly"]), str(c["critterOnly"]), str(c["bStructural12to60"]),
               "%d (%d/%d/%d)" % (c["columnBlocked"], c["columnBlockedBy_structural"], c["columnBlockedBy_helper"], c["columnBlockedBy_critter"]),
               str(c["navFloor"])]
        if has_dormant_any:
            row.append(str(c["dormantInBand"]))
        lines.append(" | ".join(row))
    write(out_dir, "survey-rates.txt", lines)

    keys = ["cells", "B_none", "B_helper", "B_critter", "B_structural", "Ahit", "downOnly_structural", "downOnly_helper", "downOnly_critter", "stacked"]
    lines = ["area | " + " | ".join(keys)]
    for area, c in classes + [("TOTAL", tot_classes)]:
        lines.append(area + " | " + " | ".join(str(c[k]) for k in keys))
    write(out_dir, "survey-classes.txt", lines)

    lines = ["run %s" % summary_out["run"], "PASS every expected area sampled, with a file and no truncation (%d areas)" % len(summary),
             "PASS no unexpected survey files", "PASS totals agree: %s" % totals, "PASS per-area cells agree across summary, rates and classes"]
    recorded = sum(v["floorFromNavmesh"] for v in floor_nav.values())
    possible = sum(v["possibleNavmeshFallback"] for v in floor_nav.values())
    where = ", ".join("%s %d" % (k, v["floorFromNavmesh"] + v["possibleNavmeshFallback"]) for k, v in sorted(floor_nav.items()) if v["floorFromNavmesh"] + v["possibleNavmeshFallback"])
    if all(v["floorSourceRecorded"] for v in floor_nav.values()):
        lines.append("NOTE floor source recorded: %d of %d cells on the navmesh fallback (%s)" % (recorded, total_samples, where or "none"))
    else:
        lines.append("NOTE floor source not recorded (run predates it): %d of %d cells have floorY == navY and may be navmesh fallbacks (%s); every other cell took the placement-mask floor"
                     % (possible + recorded, total_samples, where or "none"))
    write(out_dir, "survey-validation.txt", lines)
    print("\n".join(lines))


def write(out_dir, name, lines):
    with open(os.path.join(out_dir, name), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
