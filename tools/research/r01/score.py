"""Score each overhead method against the independent per-point label (interpretations.json 'truth').
Usage: python -I score.py <points-run-dir> <interpretations.json>"""
import json, sys, os, collections
run, ip = sys.argv[1], sys.argv[2]
truth = json.load(open(ip, encoding="utf-8"))
pts = [p for p in json.load(open(os.path.join(run, "r01-points.json"), encoding="utf-8-sig")) if not p.get("route") and not p["id"].startswith("CTRL")]
def ru(p):
    r = p.get("renderUp") or {}
    return None if r.get("y") is None else r["y"] - p["floorY"]
def dn(p):
    return None if p.get("downFirstAboveY") is None else p["downFirstAboveY"] - p["floorY"]
methods = {"A (orig, mask 2097409)": lambda p: p.get("probeA"), "B (orig, all layers)": lambda p: p.get("probeB"),
           "down sweep": dn, "render up": ru, "column 0.4 m capsule": lambda p: "COL"}
score = collections.defaultdict(collections.Counter)
rows = []
for p in pts:
    t = truth[p["id"]]["truth"]
    inrange = t is not None and t <= 12
    line = [p["id"], "clear" if not inrange else "obstr %.1f" % t]
    for m, f in methods.items():
        if m.startswith("column"):
            c = p.get("columnClearTo")
            blocked_at = 2.0 if c is None else (None if c >= 12 else c + 1)
            if not inrange:
                v = "correct" if blocked_at is None else "misleading"
            else:
                v = "missed" if blocked_at is None else ("correct" if t - 1.3 <= blocked_at <= t + 1.0 else "wrong-height")
        else:
            x = f(p)
            if not inrange:
                v = "correct" if (x is None or x > 12) else "misleading"
            else:
                v = "missed" if (x is None or x > 12) else ("correct" if abs(x - t) <= 0.6 else "wrong-height")
        score[m][v] += 1
        line.append(v)
    rows.append(line)
print("id | truth | " + " | ".join(methods))
for r in rows: print(" | ".join(r))
print()
n = len(pts)
for m, c in score.items():
    print("%s: n=%d %s" % (m, n, dict(c)))
