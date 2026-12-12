"""Score each overhead method against the per-point label (interpretations.json "truth": the obstruction height above the
floor in metres, or null for none).

Usage: python -I score.py <points-run-dir> <interpretations.json> [<out.txt>]

A label within 12 m is an in-range obstruction; null or above 12 m is clear within the band. Rays and the render probe
are correct within 0.6 m of the label; the capsule column is scored by its FIRST BLOCKED height (one metre above its last
clear height, or 2 m when no tested height is clear), correct from 1.3 m below to 1.0 m above the label because it steps
in whole metres. Fails (exit 1) if the run does not validate or any planned point lacks a label.
"""
import collections
import os
import sys

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import fail_if, load_json, planned_points  # noqa: E402
from validate_points import validate  # noqa: E402

BAND = 12.0


def first_blocked(clear):
    if clear is None:
        return 2.0
    return None if clear >= BAND else clear + 1.0


def main(run, ip, out=None):
    problems, _, _, _, _, _ = validate(run)  # numerical evidence only: the stills are judged separately
    fail_if(problems, "points run (validate_points)")
    points, _, _, _ = planned_points()
    truth = load_json(ip)
    fail_if(["no label for %s" % p for p in points if p not in truth or "truth" not in truth[p]], "labels")
    by_id = {p["id"]: p for p in load_json(os.path.join(run, "r01-points.json"))}
    pts = [by_id[i] for i in points]

    def ru(p):
        r = p.get("renderUp") or {}
        return None if r.get("y") is None else r["y"] - p["floorY"]

    def dn(p):
        return None if p.get("downFirstAboveY") is None else p["downFirstAboveY"] - p["floorY"]

    methods = {"A (original, placement mask)": lambda p: p.get("probeA"), "B (original, all layers)": lambda p: p.get("probeB"),
               "downward sweep": dn, "render up (4 deg cone)": ru, "capsule column (first blocked)": None}
    score = collections.defaultdict(collections.Counter)
    missed = collections.defaultdict(list)
    rows = []
    obstructed = [p["id"] for p in pts if truth[p["id"]]["truth"] is not None and truth[p["id"]]["truth"] <= BAND]
    for p in pts:
        t = truth[p["id"]]["truth"]
        inrange = t is not None and t <= BAND
        line = [p["id"], "obstruction %.2f" % t if inrange else ("clear (%.1f above band)" % t if t is not None else "clear")]
        for m, f in methods.items():
            if f is None:
                x = first_blocked(p.get("columnClearTo"))
                lo, hi = (t - 1.3, t + 1.0) if inrange else (None, None)
            else:
                x = f(p)
                if x is not None and x > BAND:
                    x = None
                lo, hi = (t - 0.6, t + 0.6) if inrange else (None, None)
            if not inrange:
                v = "correct" if x is None else "misleading"
            else:
                v = "missed" if x is None else ("correct" if lo <= x <= hi else "wrong-height")
            if v == "missed":
                missed[m].append(p["id"])
            score[m][v] += 1
            line.append(v if x is None or v != "correct" else "%s %.2f" % (v, x))
        rows.append(line)

    n, k = len(pts), len(obstructed)
    out_lines = ["run %s; labels %s" % (os.path.basename(run.rstrip("/\\")), os.path.basename(ip)),
                 "points %d: %d in-range obstructions (label <= 12 m: %s), %d clear within the band" % (n, k, ", ".join(obstructed), n - k), "",
                 "id | label | " + " | ".join(methods)]
    out_lines += [" | ".join(r) for r in rows]
    out_lines.append("")
    for m in methods:
        c = score[m]
        out_lines.append("%s: correct %d, missed %d/%d in-range %s, misleading %d/%d clear, wrong height %d"
                         % (m, c["correct"], c["missed"], k, missed[m], c["misleading"], n - k, c["wrong-height"]))
    text = "\n".join(out_lines)
    print(text)
    if out:
        with open(out, "w", encoding="utf-8", newline="\n") as f:
            f.write(text + "\n")


if __name__ == "__main__":
    if len(sys.argv) not in (3, 4):
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
