"""Validate one r01-ceiling-points run for completeness before any table is built from it.

Usage: python -I validate_points.py <points-run-dir> [<out.txt>]

Fails (exit 1) unless the run contains every planned point and route (tools/RuntimeHarness/CeilingPoints.cs), the
instrument controls with their designed readings, both reload-repeat points matching their first measurement, no
render-probe error, and the up/level/game still for every measured point. Runs made before the dormant-geometry
correction have no dormant controls: that is reported as NOT MEASURED (not as a pass) and does not fail the run, but
nothing in such a run may be used for dormant-geometry claims.
"""
import os
import sys

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import fail_if, load_json, planned_points, r01_record  # noqa: E402


UNIT_HINTS = ("[cross-area objects]", "[dynamic objects]", "ClothCollider", "Ragdoll", "UMA_")


def scene_dormant(point):
    """Dormant objects over the point that belong to the scene, not to a unit. Runs before harness field unitAttached use
    path hints (unit containers, cloth and ragdoll colliders, skinned meshes, unit/decal/cloth layers 9, 16, 17)."""
    out = set()
    for o in (point.get("dormantColumn") or {}).get("inBand") or []:
        if "unitAttached" in o:
            if o["unitAttached"]:
                continue
        elif any(h in o["path"] for h in UNIT_HINTS) or o["kind"] == "SkinnedMeshRenderer" or o["layer"].split(":")[0] in ("9", "16", "17"):
            continue
        out.add((o["path"], o["kind"], tuple(o["worldY"])))
    return out


def near(value, expected, tol):
    return value is not None and abs(value - expected) <= tol


def validate(run):
    points, routes, repeat, control_point = planned_points()
    data = load_json(os.path.join(run, "r01-points.json"))
    _, r01 = r01_record(run)
    by_id = {p["id"]: p for p in data}
    problems, notes = [], []

    missing = [i for i in points + routes if i not in by_id]
    if missing:
        problems.append("missing planned measurements: %s" % missing)
    for a in r01.get("areas", []):
        if (a.get("status") is not None and a.get("status") != "measured") or a.get("loaded") is False:
            problems.append("area %s not measured: %s" % (a.get("area"), a.get("status")))

    # Instrument controls (designed readings).
    ctrl = by_id.get("CTRL-synthetic")
    if ctrl is None:
        problems.append("instrument controls missing")
    else:
        floor = ctrl["floorY"]
        box, quad, after = ctrl.get("box") or {}, ctrl.get("quadFacingUp") or {}, ctrl.get("afterRemoval") or {}
        ru = (box.get("renderUp") or {}).get("y")
        checks = [
            ("box probeA 5.0", near(box.get("probeA"), 5.0, 0.05)), ("box probeB 5.0", near(box.get("probeB"), 5.0, 0.05)),
            ("box render-up 5.0", ru is not None and near(ru - floor, 5.0, 0.1)),
            ("quad missed by probeA", quad.get("probeA") is None), ("quad missed by probeB", quad.get("probeB") is None),
            ("quad missed by render-up", (quad.get("renderUp") or {}).get("distance") is None and "error" not in (quad.get("renderUp") or {})),
            ("quad found by the down sweep at 7.0", quad.get("down") is not None and near(quad["down"] - floor, 7.0, 0.05)),
            ("render reads the floor from 2 m", near((ctrl.get("renderFloorFrom2m") or {}).get("distance"), 2.0, 0.1)),
            ("nothing after removal", all(after.get(k) is None for k in ("probeA", "probeB", "down"))),
        ]
        for name, ok in checks:
            if not ok:
                problems.append("control: " + name)
        dormant = ctrl.get("dormant")
        if dormant is None:
            notes.append("dormant-geometry controls: NOT MEASURED in this run (made before the correction)")
        elif not dormant.get("passed"):
            problems.append("dormant-geometry controls failed: %s" % dormant.get("problems"))
        else:
            notes.append("dormant-geometry controls: PASS (%d found; engine Collider.bounds empty for all: %s)"
                         % (len(dormant.get("found", [])), dormant.get("engineBoundsEmptyForAllControls")))

    # Reload repeat.
    again = {p["id"]: p for p in (r01.get("reload") or {}).get("points") or []}
    for pid in repeat:
        a, b = by_id.get(pid), again.get(pid + "-reload")
        if a is None or b is None:
            problems.append("repeat %s: %s missing" % (pid, "first" if a is None else "repeat"))
            continue
        for key in ("floorY", "probeA", "probeB", "downFirstAboveY", "columnClearTo"):
            if a.get(key) != b.get(key):
                problems.append("repeat %s: %s %s vs %s" % (pid, key, a.get(key), b.get(key)))
        if "dormantColumn" in a and scene_dormant(a) != scene_dormant(b):
            problems.append("repeat %s: scene dormant geometry differs: %s" % (pid, sorted(scene_dormant(a) ^ scene_dormant(b))[:4]))
        ra, rb = (a.get("renderUp") or {}).get("y"), (b.get("renderUp") or {}).get("y")
        if (ra is None) != (rb is None) or (ra is not None and abs(ra - rb) > 0.05):
            problems.append("repeat %s: renderUp %s vs %s" % (pid, ra, rb))

    # Render-probe errors anywhere in the run.
    errors = []

    def walk(o, path):
        if isinstance(o, dict):
            if "error" in o and path.endswith(("renderUp", "renderDown", "renderFloorFrom2m")):
                errors.append("%s: %s" % (path, o["error"]))
            for k, v in o.items():
                walk(v, path + "." + k)
        elif isinstance(o, list):
            for i, v in enumerate(o):
                walk(v, "%s[%d]" % (path, i))
    walk(data, "points")
    walk(list(again.values()), "reload")
    if errors:
        problems.append("render-probe errors: %s" % errors[:5])

    # Stills for every measured point (and repeat).
    ids = [i for i in points if i in by_id] + [i + "-reload" for i in repeat if i + "-reload" in again]
    absent = [n for i in ids for n in ("r01-%s-up.png" % i, "r01-%s-level.png" % i, "r01-%s-game.png" % i)
              if not os.path.exists(os.path.join(run, n)) or os.path.getsize(os.path.join(run, n)) == 0]
    if absent:
        problems.append("stills missing: %s" % absent[:6])

    result = load_json(os.path.join(run, "runtime-result.json"))
    failed = [c["name"] for c in result.get("checks", []) if not c.get("passed")]
    notes.append("harness verdict: status %s; failed checks: %s" % (result.get("status"), failed or "none"))
    vis = [c for c in result.get("checks", []) if c.get("name") == "r01: game-camera stills show the scene"]
    if vis:
        # The game-camera stills illustrate; they measure nothing. A dark still is listed (never hidden) but does not
        # reject the measurements: the harness check fails the run's own verdict, and the report names each one.
        notes.append("game-camera stills: %s; below %s visible: %s" % ("all show the scene" if vis[0]["passed"] else "NOT ALL show the scene",
                                                                   vis[0]["data"].get("threshold"), vis[0]["data"].get("dark") or "none"))
    else:
        notes.append("game-camera stills: NOT CHECKED in this run (made before the fog-of-war correction; see still_visibility.ps1)")

    return problems, notes, len(points), len(routes)


def main(run, out=None):
    problems, notes, n_points, n_routes = validate(run)
    fail_if(problems, "points run %s" % os.path.basename(run.rstrip("/\\")))
    lines = ["run %s" % os.path.basename(run.rstrip("/\\")),
             "PASS every planned point (%d) and route (%d) measured" % (n_points, n_routes),
             "PASS instrument controls read as designed", "PASS reload repeat reproduced", "PASS no render-probe errors",
             "PASS up/level/game still present for every measured point"] + notes
    print("\n".join(lines))
    if out:
        with open(out, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
