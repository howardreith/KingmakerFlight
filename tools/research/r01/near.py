"""Print survey grid cells near a point: python -I near.py <run> <area> <x> <z> <radius>"""
import json, sys, math
run, area, x, z, r = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
d = json.load(open(run + "/r01-survey-" + area + ".json", encoding="utf-8-sig"))
n = d["names"]
rows = sorted((math.hypot(g[0] - x, g[1] - z), g) for g in d["grid"] if math.hypot(g[0] - x, g[1] - z) <= r)
for dist, g in rows[:25]:
    print("d%.1f x%.1f z%.1f nav%.2f fl%.2f %s A=%s B=%s %s down=%s %s col=%s %s st=%s" % (dist, g[0], g[1], g[2], g[3], (g[4] or "")[:14], g[5], g[6], n[g[7]][:28] if g[7] is not None else "", g[8], n[g[9]][:28] if g[9] is not None else "", g[11], n[g[12]][:22] if g[12] is not None else "", g[13]))
