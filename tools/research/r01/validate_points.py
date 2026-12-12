"""Validate one r01-ceiling-points run for completeness before any table is built from it.

Usage: python -I validate_points.py <points-run-dir> [<out.txt>]

Two verdicts, kept apart:

NUMERICAL EVIDENCE: every planned point and route (tools/RuntimeHarness/CeilingPoints.cs), the instrument controls with
their designed readings, both reload-repeat points complete (the same measurement checks as every point) and matching
their first measurement, and no render-probe error. The reload comparison uses the strongest comparison the capture
supports, and says which:
  full     the harness's scene signature (every scene dormant object over the column as path|kind|min|max, duplicates
           included) is compared as a multiset, and the result must agree with the harness's own reload verdict;
  legacy   captures that predate the signature: scene objects compared as a set without multiplicity (unitAttached
           recorded), or by path hints (not recorded), or not at all (no dormant record). The harness verdict of such a
           capture used an earlier comparison and is reported, not required to agree.

STILLS: the up/level/game still for every measured point is a structurally complete PNG (chunk CRCs, header, image data
of the right size; missing, empty, truncated or corrupt files fail), and the game-camera stills are not systematically
dark. Darkness is recomputed here from each file's pixels with the harness's own metric, never taken from the run's
summary: more than a quarter of the game stills below the threshold fails, and so does a harness record that
disagrees with the pixels. Individually dark stills are listed, not failed: they illustrate, they measure nothing.
A run whose numbers are complete but whose stills fail is written out with both verdicts and exits 1.

Runs made before the dormant-geometry correction have no dormant controls: that is reported as NOT MEASURED (not as a
pass) and does not fail the run, but nothing in such a run may be used for dormant-geometry claims.
"""
import hashlib
import os
import sys
from collections import Counter

sys.dont_write_bytecode = True  # keep the repository free of __pycache__
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # run with -I: the shared module sits beside this script
from r01common import checks_differ, decoded, fail_if, load_json, planned_points, r01_record, still_problem, timeline_checks, timeline_events  # noqa: E402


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
        out.add((o["path"], o["kind"], tuple(o["worldY"]), tuple(o.get("worldMin") or ()), tuple(o.get("worldMax") or ())))
    return out


# Every field both P and P' record for every point.
POINT_KEYS = ("area", "columnBlock", "columnClearTo", "downAll", "downFirstAbove", "downFirstAboveY", "expectation", "floorAmbiguous",
              "floorY", "groundBelowFromNav", "groundBelowFromPoint", "id", "label", "localMapBoundsY", "localMapIndoor", "localMapPart",
              "losBlockersWithin12m", "navHorizontalOffset", "navNearest", "offsets", "originInside", "placementFromAltitude", "probeA",
              "probeAHit", "probeAOverheadY", "probeB", "probeBHit", "probeBOverheadY", "renderDown", "renderUp", "stackedUpFacing",
              "target", "upAll", "xyz")
DORMANT_COLUMN_KEYS = ("inBandCount", "inBandColliders", "above12to60Count", "inBand")
INBAND_KEYS = ("name", "path", "kind", "layer", "collider", "inactiveObject", "worldY")
CONTROL_BOX_KEYS = ("probeA", "probeB", "down", "renderUp", "column")
CONTROL_QUAD_KEYS = ("probeA", "probeB", "down", "renderUp", "renderDown", "column")
# Recorded from the third harness revision on (a run whose points carry floorSource must carry all of them).
POINT_KEYS_V3 = ("floorSource", "columnFirstBlocked", "dormantColumn")
MAX_DARK_SHARE = 0.25
STILL_CHECKS = ("r01: game-camera stills usable", "r01: game-camera stills show the scene")
GAME_STILL_MIN_VISIBLE = 0.25   # CeilingResearch.GameStillMinVisible
VISIBILITY_TOLERANCE = 0.05     # one sample row of difference between the frame and the file
ROUTE_ALTITUDES = (3, 5, 7, 9)
OFFSET_KEYS = ("dx", "dz", "floorY", "probeA", "probeB", "downFirstAboveY")
OFFSETS = {(0.5, 0), (-0.5, 0), (0, 0.5), (0, -0.5), (1, 0), (-1, 0), (0, 1), (0, -1)}
PLACEMENT_KEYS = ("altitude", "surfaceY", "jump", "surface")
PLACEMENT_ALTITUDES = (0.5, 3, 5, 7, 9)
# Readings that are a number, or null for "no hit" (never a boolean or a string).
NUMERIC_READINGS = ("probeA", "probeB", "probeAOverheadY", "probeBOverheadY", "downFirstAboveY", "columnClearTo", "columnFirstBlocked",
                    "navHorizontalOffset")
NUMERIC_OFFSET = ("floorY", "probeA", "probeB", "downFirstAboveY")
NUMERIC_PLACEMENT = ("surfaceY", "jump")
# Every required check of the third harness revision's points scenario (scripts/runtime/FlightLab.Common.ps1); a run
# that records the floor source was made by it, so each record must be present.
REQUIRED_V3 = ("r01: physics environment recorded", "r01: every planned area loaded", "r01: every planned point measured",
               "r01: every planned route measured", "r01: instrument controls as expected", "r01: dormant-geometry positive controls found",
               "r01: reload repeat reproduced", "r01: no render-probe errors", "r01: every still written", "r01: game-camera stills usable",
               "r01: points measured")
STILL_RECORDS = ("r01: every still written", "r01: game-camera stills usable")
DORMANT_CONTROLS = {"KF-R01-dormant-inactive-box": (5.0, 5.2), "KF-R01-dormant-disabled-box": (6.0, 6.2), "KF-R01-dormant-inactive-quad": (7.0, 7.0)}


def num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


# A render probe looks from a fixed origin above the floor: up from floor + 0.5 m, down from floor + 60 m, and the
# control's floor read from floor + 2 m. A hit's height is therefore fixed by its distance (true within 0.001 m of every
# measurement in P, P' and P''), and a miss has no height and no coverage.
RENDER_ORIGINS = {"renderUp": (0.5, 1), "renderDown": (60.0, -1), "renderFloorFrom2m": (2.0, -1)}


def render_problems(label, key, r, floor):
    """None-or-problem list for one render record that ran (a dict with a distance and no error)."""
    off, sign = RENDER_ORIGINS[key]
    d, y, cov = r.get("distance"), r.get("y"), r.get("coveredAt60")
    if not num(cov):
        return ["%s: %s coverage is not a number" % (label, key)]
    if d is None:
        return [] if y is None and cov == 0 else ["%s: %s records no hit but a height or coverage (%s, %s)" % (label, key, y, cov)]
    if not num(d) or not num(y):
        return ["%s: %s distance and height must be numbers" % (label, key)]
    if abs(y - (floor + off + sign * d)) > 0.005 or cov <= 0:
        return ["%s: %s height %s does not follow from its distance %s over floor %s" % (label, key, y, d, floor)]
    return []


def in_band(p, lo, hi):
    """The harness lists an object over a point only when its box overlaps the body column there: within 0.4 m of the
    point horizontally, reaching above floor + 0.3 m and starting below floor + 12 m (CeilingResearch.DormantInColumn;
    true of all 181 boxed entries in P'')."""
    xyz, floor = p.get("xyz"), p.get("floorY")
    if not (isinstance(xyz, list) and len(xyz) == 3 and all(num(v) for v in xyz)) or not num(floor):
        return False
    x, z, tol = xyz[0], xyz[2], 0.001
    return (x + 0.4 + tol >= lo[0] and x - 0.4 - tol <= hi[0] and z + 0.4 + tol >= lo[2] and z - 0.4 - tol <= hi[2]
            and hi[1] >= floor + 0.3 - tol and lo[1] <= floor + 12 + tol)


def signature_entry(s):
    """A scene-signature entry 'path|kind|[min x,y,z]|[max x,y,z]' as (path, kind, min, max); None if malformed."""
    import json
    parts = s.rsplit("|", 3) if isinstance(s, str) else []
    if len(parts) != 4:
        return None
    try:
        lo, hi = json.loads(parts[2]), json.loads(parts[3])
    except ValueError:
        return None
    if not (isinstance(lo, list) and isinstance(hi, list) and len(lo) == 3 and len(hi) == 3 and all(num(v) for v in lo + hi)):
        return None
    return parts[0], parts[1], tuple(lo), tuple(hi)


def column_signature_problems(pid, dc):
    """A full capture lists each dormant object over the column with its box (inBand, at most 40) and every scene object
    once more in its signature. The two must agree: each listed scene object's height is its box's, and its box is a
    signature entry (all of them, as a multiset, when the list is not capped). Otherwise a listed height could be moved
    without the signature, which the reload comparison uses, noticing."""
    out = []
    sig = [signature_entry(s) for s in dc["sceneSignature"]]
    if any(e is None for e in sig):
        return ["%s: malformed scene signature entry" % pid]
    listed = []
    for o in dc["inBand"]:
        if not isinstance(o.get("unitAttached"), bool):
            return ["%s: a dormant column entry lacks a true/false unitAttached" % pid]
        if o["unitAttached"]:
            continue
        lo, hi = o.get("worldMin"), o.get("worldMax")
        if not (isinstance(lo, list) and isinstance(hi, list) and len(lo) == 3 and len(hi) == 3 and all(num(v) for v in lo + hi)):
            return ["%s: a scene dormant entry lacks its box" % pid]
        if abs(o["worldY"][0] - lo[1]) > 0.002 or abs(o["worldY"][1] - hi[1]) > 0.002:
            out.append("%s: dormant entry %s has worldY %s against its box %s..%s" % (pid, o["path"], o["worldY"], lo[1], hi[1]))
        listed.append((o["path"], o["kind"], tuple(lo), tuple(hi)))

    def same(a, b):
        return a[0] == b[0] and a[1] == b[1] and all(abs(x - y) <= 0.0005 for x, y in zip(a[2] + a[3], b[2] + b[3]))
    pool = list(sig)
    for e in listed:
        k = next((i for i, s in enumerate(pool) if same(e, s)), None)
        if k is None:
            out.append("%s: dormant entry %s is not in the scene signature" % (pid, e[0]))
        else:
            pool.pop(k)
    if dc["inBandCount"] <= 40 and not out and pool:
        out.append("%s: scene signature holds %d objects the column does not list" % (pid, len(pool)))
    return out


def point_problems(p, v3=False):
    """A measurement must be present, not merely its id: every reading key exists (null is a reading: no hit), the
    render probes ran (a distance key, no error), 8 offsets and 5 placement altitudes were taken; in a third-revision run
    also the floor source, first blocked height and the dormant column with its scene signature."""
    out = []
    for k in POINT_KEYS + (POINT_KEYS_V3 if v3 else ()):
        if k not in p:
            out.append("%s: %s absent" % (p["id"], k))
    if not num(p.get("floorY")):
        out.append("%s: no floor" % p["id"])
    bad = [k for k in NUMERIC_READINGS if k in p and p[k] is not None and not num(p[k])]
    bad += ["offsets." + k for o in p.get("offsets") or [] if isinstance(o, dict) for k in NUMERIC_OFFSET if o.get(k) is not None and not num(o.get(k))]
    bad += ["placementFromAltitude." + k for o in p.get("placementFromAltitude") or [] if isinstance(o, dict)
            for k in NUMERIC_PLACEMENT if o.get(k) is not None and not num(o.get(k))]
    if bad:
        out.append("%s: readings that are neither a number nor null: %s" % (p["id"], sorted(set(bad))[:5]))
    for k in ("renderUp", "renderDown"):
        r = p.get(k)
        if not isinstance(r, dict) or "distance" not in r or "error" in r:
            out.append("%s: %s did not run" % (p["id"], k))
        elif r["distance"] is not None and not num(r.get("y")):
            out.append("%s: %s has a distance but no height" % (p["id"], k))
        elif num(p.get("floorY")):
            out += render_problems(p["id"], k, r, p["floorY"])
    offsets = p.get("offsets") if isinstance(p.get("offsets"), list) else []
    if any(not isinstance(o, dict) or any(k not in o for k in OFFSET_KEYS) for o in offsets) \
            or {(o.get("dx"), o.get("dz")) for o in offsets if isinstance(o, dict)} != OFFSETS or len(offsets) != 8:
        out.append("%s: offsets incomplete (8 positions, each with %s)" % (p["id"], ", ".join(OFFSET_KEYS)))
    placement = p.get("placementFromAltitude") if isinstance(p.get("placementFromAltitude"), list) else []
    if any(not isinstance(o, dict) or any(k not in o for k in PLACEMENT_KEYS) for o in placement) \
            or sorted(o.get("altitude") for o in placement if isinstance(o, dict)) != list(PLACEMENT_ALTITUDES):
        out.append("%s: placement altitudes incomplete (%s, each with %s)" % (p["id"], PLACEMENT_ALTITUDES, ", ".join(PLACEMENT_KEYS)))
    # The raw ray lists must hold what the summary readings were taken from (true of every measurement in P and P'): the
    # downward list meets the floor and the first surface above it, the upward list meets both probes' hits.
    lists = {k: p.get(k) for k in ("upAll", "downAll", "originInside", "losBlockersWithin12m")}
    if any(not isinstance(v, list) for v in lists.values()):
        out.append("%s: a raw ray or blocker list is not a list" % p["id"])
    elif num(p.get("floorY")):
        down = [h.get("y") for h in lists["downAll"] if isinstance(h, dict) and num(h.get("y"))]
        up = [h.get("y") for h in lists["upAll"] if isinstance(h, dict) and num(h.get("y"))]
        if not any(abs(y - p["floorY"]) < 0.06 for y in down):
            out.append("%s: the downward ray list does not meet the floor" % p["id"])
        if num(p.get("downFirstAboveY")) and not any(abs(y - p["downFirstAboveY"]) < 0.002 for y in down):
            out.append("%s: the downward ray list does not hold the first surface above the floor" % p["id"])
        for k in ("probeAOverheadY", "probeBOverheadY"):
            if num(p.get(k)) and not any(abs(y - p[k]) < 0.002 for y in up):
                out.append("%s: the upward ray list does not hold the %s hit" % (p["id"], k[:6]))
    dc = p.get("dormantColumn")
    if dc is not None:
        if not isinstance(dc, dict) or any(k not in dc for k in DORMANT_COLUMN_KEYS) or not isinstance(dc.get("inBand"), list):
            out.append("%s: dormant column incomplete" % p["id"])
        elif len(dc["inBand"]) != min(dc["inBandCount"], 40) or not 0 <= dc["inBandColliders"] <= dc["inBandCount"]:
            out.append("%s: dormant column lists %d objects for a count of %s" % (p["id"], len(dc["inBand"]), dc["inBandCount"]))
        elif any(not isinstance(o, dict) or any(k not in o for k in INBAND_KEYS) or not isinstance(o.get("worldY"), list) or len(o["worldY"]) != 2
                 or not all(num(y) for y in o["worldY"]) or not isinstance(o.get("path"), str)
                 for o in dc["inBand"]):
            out.append("%s: a dormant column entry lacks %s (worldY two numbers)" % (p["id"], ", ".join(INBAND_KEYS)))
        elif isinstance(dc.get("sceneSignature"), list) and len(dc["sceneSignature"]) != dc.get("sceneInBandCount"):
            out.append("%s: scene signature has %d entries for %s scene objects" % (p["id"], len(dc["sceneSignature"]), dc.get("sceneInBandCount")))
        else:
            # Every entry that carries its box (all of them from the second harness revision's boxes on) must have the
            # box's height: unit-attached entries too, whose listed heights also reach samples.csv.
            for o in dc["inBand"]:
                lo, hi = o.get("worldMin"), o.get("worldMax")
                if lo is None and hi is None and not v3:
                    continue
                if not (isinstance(lo, list) and isinstance(hi, list) and len(lo) == 3 and len(hi) == 3 and all(num(v) for v in lo + hi)):
                    out.append("%s: dormant entry %s lacks its box" % (p["id"], o["path"]))
                elif abs(o["worldY"][0] - lo[1]) > 0.002 or abs(o["worldY"][1] - hi[1]) > 0.002:
                    out.append("%s: dormant entry %s has worldY %s against its box %s..%s" % (p["id"], o["path"], o["worldY"], lo[1], hi[1]))
                elif not in_band(p, lo, hi):
                    out.append("%s: dormant entry %s lies outside the column it is listed for (box %s..%s)" % (p["id"], o["path"], lo, hi))
            if isinstance(dc.get("sceneSignature"), list):
                out += column_signature_problems(p["id"], dc)
    # The capsule column is tested at 2, 3, ... 12 m: "clear to" is the last clear height and "first blocked" the next
    # one, with the blocking collider named; clear to 12 m means nothing blocked (true of every measurement in P, P', P'').
    clear, first, block = p.get("columnClearTo"), p.get("columnFirstBlocked", "absent"), p.get("columnBlock")
    if clear not in (None,) + tuple(float(h) for h in range(2, 13)):
        out.append("%s: column clear to %r is not a tested height" % (p["id"], clear))
    elif clear == 12.0:
        if block is not None or first not in (None, "absent"):
            out.append("%s: column clear to 12 m but blocked (%s, first blocked %s)" % (p["id"], block, first))
    elif block is None or (first != "absent" and first != (clear + 1 if clear is not None else 2.0)):
        out.append("%s: column clear to %s but first blocked %s by %s" % (p["id"], clear, first, block))
    if v3:
        if p.get("floorSource") not in ("mask", "nav", "planned"):
            out.append("%s: floor source %r" % (p["id"], p.get("floorSource")))
        if not isinstance((p.get("dormantColumn") or {}).get("sceneSignature"), list):
            out.append("%s: dormant scene signature absent" % p["id"])
    return out


def repeat_capability(a, b):
    """The strongest dormant comparison both captures support."""
    da, db = a.get("dormantColumn"), b.get("dormantColumn")
    if isinstance(da, dict) and isinstance(db, dict):
        if isinstance(da.get("sceneSignature"), list) and isinstance(db.get("sceneSignature"), list):
            return "full"
        if all("unitAttached" in o for o in (da.get("inBand") or []) + (db.get("inBand") or [])):
            return "legacy: scene set without multiplicity"
        return "legacy: scene set by path hints"
    return "legacy: no dormant record"


def route_problems(r):
    sweeps = r.get("sweeps") or []
    alts = sorted(int(s.get("altitude", -1)) for s in sweeps)
    out = [] if tuple(alts) == ROUTE_ALTITUDES else ["%s: sweeps at %s, expected %s" % (r["id"], alts, list(ROUTE_ALTITUDES))]
    for s in sweeps:
        for k in ("startOverlap", "endOverlap", "hits", "firstHitFraction"):
            if k not in s:
                out.append("%s: sweep %s lacks %s" % (r["id"], s.get("altitude"), k))
    return out


def planned_areas():
    """Distinct enter points of the planned sample set (CeilingPoints.cs)."""
    import re
    from r01common import POINTS_SOURCE
    text = open(POINTS_SOURCE, encoding="utf-8").read()
    return sorted(set(re.findall(r'new CeilingPoint\("[^"]+", "[^"]+", (\w+),', text)))


def near(value, expected, tol):
    return value is not None and abs(value - expected) <= tol


def validate(run):
    points, routes, repeat, control_point = planned_points()
    data = load_json(os.path.join(run, "r01-points.json"))
    _, r01 = r01_record(run)
    by_id = {p["id"]: p for p in data}
    problems, notes = [], []
    v3 = any("floorSource" in p for p in data if not p.get("route"))
    # A run that recorded the dormant column for any point must have it for every point (P has none; P' has all).
    with_dormant = any("dormantColumn" in p for p in data if not p.get("route"))

    # The runtime record carries its own copy of every point (true of P, P' and P''): the file must be that copy.
    if not isinstance(r01.get("points"), list):
        problems.append("the runtime record's copy of the points is absent")
    elif r01["points"] != data:
        differ = sorted({q.get("id") for q in data} ^ {q.get("id") for q in r01["points"]}
                        | {q["id"] for q in data if isinstance(q, dict) and q.get("id") in {x.get("id") for x in r01["points"]}
                           and q != next(x for x in r01["points"] if x.get("id") == q["id"])})
        problems.append("r01-points.json differs from the runtime record's points: %s" % differ[:6])
    missing = [i for i in points + routes if i not in by_id]
    if missing:
        problems.append("missing planned measurements: %s" % missing)
    for i in points:
        if i in by_id:
            # The control point (SL1) is a measured point like any other; it also carries the instrument controls.
            problems += point_problems(by_id[i], v3)
            if with_dormant and not isinstance(by_id[i].get("dormantColumn"), dict):
                problems.append("%s: dormant column absent (the run records it for other points)" % i)
    # Every point of a run records the same fields (true of P and P'): a field missing from one point is missing evidence.
    measured_points = [by_id[i] for i in points if i in by_id]
    fields = set().union(*[set(q) for q in measured_points]) if measured_points else set()
    for q in measured_points:
        if set(q) != fields:
            problems.append("%s: fields %s missing (other points record them)" % (q["id"], sorted(fields - set(q))[:5]))
    for i in routes:
        if i in by_id:
            problems += route_problems(by_id[i])
    areas = r01.get("areas") or []
    if len(areas) != len(planned_areas()):
        problems.append("%d area records, %d planned" % (len(areas), len(planned_areas())))
    for a in areas:
        loaded = a.get("loadedBy") == "fixture" or a.get("loaded") is True
        if not loaded or (a.get("status") is not None and a.get("status") != "measured"):
            problems.append("area %s not measured: status %s, loaded %s" % (a.get("area"), a.get("status"), a.get("loaded")))

    # Instrument controls (designed readings).
    ctrl = by_id.get("CTRL-synthetic")
    if ctrl is None:
        problems.append("instrument controls missing")
    else:
        floor = ctrl["floorY"]
        box, quad, after = ctrl.get("box") or {}, ctrl.get("quadFacingUp") or {}, ctrl.get("afterRemoval") or {}
        # Each control record must be present in full: an absent reading is not a "nothing found" reading.
        for part, keys in (("box", CONTROL_BOX_KEYS), ("quadFacingUp", CONTROL_QUAD_KEYS), ("afterRemoval", ("probeA", "probeB", "down"))):
            rec = ctrl.get(part)
            if not isinstance(rec, dict) or any(k not in rec for k in keys):
                problems.append("control: %s record incomplete (%s)" % (part, ", ".join(keys)))
        if not isinstance(ctrl.get("renderFloorFrom2m"), dict):
            problems.append("control: renderFloorFrom2m record absent")
        # A render probe that ran records a distance (null: nothing rendered); an emptied record is not a miss.
        for part, rec in (("box", box), ("quadFacingUp", quad)):
            for k in ("renderUp", "renderDown"):
                if k in rec and (not isinstance(rec[k], dict) or "distance" not in rec[k] or "error" in rec[k]):
                    problems.append("control: %s %s did not run" % (part, k))
        if "distance" not in (ctrl.get("renderFloorFrom2m") or {"distance": 0}):
            problems.append("control: renderFloorFrom2m did not run")
        for label, rec in (("control box", box), ("control quad", quad), ("control", ctrl)):
            for k in ("renderUp", "renderDown", "renderFloorFrom2m"):
                if isinstance(rec.get(k), dict) and "distance" in rec[k] and "error" not in rec[k] and num(floor):
                    problems += render_problems(label, k, rec[k], floor)
        ru = (box.get("renderUp") or {}).get("y")
        checks = [
            ("box probeA 5.0", near(box.get("probeA"), 5.0, 0.05)), ("box probeB 5.0", near(box.get("probeB"), 5.0, 0.05)),
            ("box render-up 5.0", ru is not None and near(ru - floor, 5.0, 0.1)),
            ("quad missed by probeA", quad.get("probeA") is None), ("quad missed by probeB", quad.get("probeB") is None),
            ("quad missed by render-up", (quad.get("renderUp") or {}).get("distance") is None and "error" not in (quad.get("renderUp") or {})),
            ("quad found by the down sweep at 7.0", quad.get("down") is not None and near(quad["down"] - floor, 7.0, 0.05)),
            ("render reads the floor from 2 m", near((ctrl.get("renderFloorFrom2m") or {}).get("distance"), 2.0, 0.1)),
            ("nothing after removal", all(after.get(k) is None for k in ("probeA", "probeB", "down"))),
            ("box column clear to 4 m (first blocked 5)", box.get("column") == 4.0),
            ("quad column clear to 7 m (first blocked 8)", quad.get("column") == 7.0),
        ]
        for name, ok in checks:
            if not ok:
                problems.append("control: " + name)
        dormant = ctrl.get("dormant")
        if dormant is None and (v3 or with_dormant):
            problems.append("dormant-geometry controls absent from a run that measures dormant geometry")
        elif dormant is None:
            notes.append("dormant-geometry controls: NOT MEASURED in this run (made before the correction)")
        else:
            # Checked in detail, not by the run's own passed flag.
            dfloor, found = dormant.get("floorY"), {f.get("name"): f for f in dormant.get("found") or []}
            bad = []
            for name, (lo, hi) in DORMANT_CONTROLS.items():
                f = found.get(name)
                if f is None or dfloor is None:
                    bad.append(name + " not recorded")
                elif abs(f["worldY"][0] - dfloor - lo) > 0.05 or abs(f["worldY"][1] - dfloor - hi) > 0.05:
                    bad.append("%s at %s, expected floor+%s..%s" % (name, f["worldY"], lo, hi))
            if not dormant.get("removed"):
                bad.append("controls not confirmed removed")
            if bad or not dormant.get("passed"):
                problems.append("dormant-geometry controls failed: %s %s" % (bad, dormant.get("problems")))
            else:
                notes.append("dormant-geometry controls: PASS (3 colliders at designed heights; engine Collider.bounds empty for all: %s)"
                             % dormant.get("engineBoundsEmptyForAllControls"))

    # A third-revision run was made by a harness that writes every one of these records; one missing is missing evidence.
    if v3:
        names = {c.get("name") for c in load_json(os.path.join(run, "runtime-result.json")).get("checks", [])}
        absent = [n for n in REQUIRED_V3 if n not in names and n not in STILL_RECORDS]
        if absent:
            problems.append("required harness records absent (third-revision run): %s" % absent)

    # Reload repeat: both transitions must have loaded.
    reload = r01.get("reload") or {}
    if (reload.get("away") or {}).get("loaded") is not True or (reload.get("back") or {}).get("loaded") is not True:
        problems.append("reload transitions not both loaded")
    again = {p["id"]: p for p in reload.get("points") or []}
    # The harness writes a points manifest from its second revision on (P' and P'', the runs with dormant columns), with
    # the reload measurements: they must equal the runtime record's.
    manifest_path = os.path.join(run, "r01-points-manifest.json")
    if not os.path.exists(manifest_path):
        if with_dormant or v3:
            problems.append("points manifest missing from a run whose harness writes one")
    elif (load_json(manifest_path).get("reload") or {}).get("points") != reload.get("points"):
        problems.append("the reload measurements differ between the runtime record and the points manifest")
    # The timeline logged each point's headline readings as it was measured (true of all 33 measurements in each run).
    logged_points = {}
    for e in timeline_events(run, "r01-point"):
        logged_points.setdefault(e.get("id"), []).append((e.get("probeA"), e.get("probeB"), e.get("down"), e.get("column")))
    for pid, q in list(by_id.items()) + list(again.items()):
        if q.get("route") or pid.startswith("CTRL") or (pid not in points and not pid.endswith("-reload")):
            continue
        mine = (q.get("probeA"), q.get("probeB"), q.get("downFirstAboveY"), q.get("columnClearTo"))
        if logged_points.get(pid) != [mine]:
            problems.append("%s: readings differ from the timeline's log of them (%s vs %s)" % (pid, mine, logged_points.get(pid)))
    capabilities, repeat_differences = set(), []
    for pid in repeat:
        a, b = by_id.get(pid), again.get(pid + "-reload")
        if a is None or b is None:
            problems.append("repeat %s: %s missing" % (pid, "first" if a is None else "repeat"))
            continue
        # The reload measurement is held to the same completeness checks as every first measurement, field for field.
        problems += ["repeat " + x for x in point_problems(b, v3)]
        if set(b) != set(a):
            problems.append("repeat %s-reload: fields differ from the first measurement: %s" % (pid, sorted(set(a) ^ set(b))[:5]))
        cap = repeat_capability(a, b)
        # The capture's capability is that of the first measurement: a reload that lacks what the first has is incomplete,
        # never a reason to compare less.
        first_cap = repeat_capability(a, a)
        if cap != first_cap:
            problems.append("repeat %s-reload: supports only '%s' where the first measurement supports '%s'" % (pid, cap, first_cap))
        capabilities.add(first_cap)
        diffs = []
        for key in ("offsets", "placementFromAltitude"):
            if a.get(key) != b.get(key):
                diffs.append("%s differ" % key)
        # Every reading repeats exactly, except what units can change: the raw ray lists are compared without unit hits,
        # the render probes by distance and height (their coverage counts include unit renderers), and the dormant column
        # by its scene objects (below).
        for key in sorted(set(a) | set(b)):
            if key in ("id", "dormantColumn", "renderUp", "renderDown"):
                continue
            va, vb = a.get(key), b.get(key)
            if key in ("upAll", "downAll"):
                va = [h for h in va or [] if not h.get("unit")]
                vb = [h for h in vb or [] if not h.get("unit")]
            if va != vb:
                diffs.append("%s %s vs %s" % (key, str(va)[:60], str(vb)[:60]))
        for key in ("renderUp", "renderDown"):
            ra, rb = a.get(key) or {}, b.get(key) or {}
            for f in ("distance", "y"):
                x, y = ra.get(f), rb.get(f)
                if (x is None) != (y is None) or (x is not None and abs(x - y) > 0.05):
                    diffs.append("%s.%s %s vs %s" % (key, f, x, y))
        if cap == "full":
            sa, sb = sorted(a["dormantColumn"]["sceneSignature"]), sorted(b["dormantColumn"]["sceneSignature"])
            if sa != sb:
                extra = (Counter(sa) - Counter(sb)) + (Counter(sb) - Counter(sa))
                diffs.append("scene dormant geometry differs (multiset): %s" % list(extra.elements())[:4])
        elif cap != "legacy: no dormant record" and scene_dormant(a) != scene_dormant(b):
            diffs.append("scene dormant geometry differs: %s" % sorted(scene_dormant(a) ^ scene_dormant(b))[:4])
        repeat_differences += ["repeat %s: %s" % (pid, x) for x in diffs]
    problems += repeat_differences
    native = [c for c in load_json(os.path.join(run, "runtime-result.json")).get("checks", []) if c.get("name") == "r01: reload repeat reproduced"]
    ours = not repeat_differences and not any(p.startswith("repeat") for p in problems)
    if capabilities == {"full"}:
        if not native:
            problems.append("reload: the harness's own reload verdict is missing")
        elif bool(native[0].get("passed")) != ours:
            problems.append("reload: this comparison says %s, the harness's own reload verdict says %s"
                            % ("reproduced" if ours else "not reproduced", "reproduced" if native[0].get("passed") else "not reproduced"))
        notes.append("reload comparison: full (complete measurements, scalar readings, scene signature as a multiset); agrees with the harness verdict")
    elif capabilities:
        notes.append("reload comparison: REDUCED, %s; harness verdict at capture: %s (made with an earlier comparison, reported, not required to agree)"
                     % (" / ".join(sorted(capabilities)), ("passed" if native[0].get("passed") else "failed") if native else "absent"))

    # The timeline logs every check as it is made, data included (true of all six runs): the runtime record's checks
    # must be those. A difference in a still check concerns the stills only; any other is missing numerical evidence.
    logged = timeline_checks(run)
    recorded = [(c.get("name"), c.get("passed"), c.get("data")) for c in load_json(os.path.join(run, "runtime-result.json")).get("checks", [])]
    timeline_stills_problem = None
    if logged is None:
        problems.append("timeline.jsonl absent: the run's checks cannot be confirmed")
    elif logged != recorded:
        differ = checks_differ(logged, recorded)
        message = "the runtime record's checks differ from the timeline's: %s" % differ
        if set(differ) <= set(STILL_RECORDS) | set(STILL_CHECKS):
            timeline_stills_problem = message
        else:
            problems.append(message)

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

    # Stills: judged apart from the numbers. Every expected still must be a complete PNG.
    stills_problems, stills_notes = ([timeline_stills_problem] if timeline_stills_problem else []), []
    ids = [i for i in points if i in by_id] + [i + "-reload" for i in repeat if i + "-reload" in again]
    bad = [(n, still_problem(os.path.join(run, n))) for i in ids for n in ("r01-%s-up.png" % i, "r01-%s-level.png" % i, "r01-%s-game.png" % i)]
    bad = ["%s %s" % (n, why) for n, why in bad if why]
    if bad:
        stills_problems.append("stills missing or corrupt: %s" % bad[:6])
    # A frozen or repeated capture: no two stills of the run show the same frame, across points and views, compared by
    # their decoded pixels, so a re-encoded copy counts (none in P, P' or P'').
    seen, decodes = {}, {}
    for i in ids:
        for kind in ("up", "level", "game"):
            path = os.path.join(run, "r01-%s-%s.png" % (i, kind))
            if still_problem(path) is None:
                decodes[(i, kind)] = decoded(path)
                seen.setdefault(decodes[(i, kind)][0], []).append("%s-%s" % (i, kind))
    same = [v for v in seen.values() if len(v) > 1]
    if same:
        stills_problems.append("identical stills (a frozen or repeated capture, same pixels): %s" % [v[:4] for v in same[:3]])
    result = load_json(os.path.join(run, "runtime-result.json"))
    # The third revision writes both still records; the second (the runs with dormant columns, P') already wrote the
    # waiting "every still written" check and its game-still record under the older name.
    required_stills = STILL_RECORDS if v3 else ("r01: every still written", "r01: game-camera stills show the scene") if with_dormant else ()
    names = {c.get("name") for c in result.get("checks", [])}
    absent = [n for n in required_stills if n not in names]
    if absent:
        stills_problems.append("required harness records absent (%s run): %s" % ("third-revision" if v3 else "second-revision", absent))
    # The harness hashed every still it found when the run ended (runtime-result "stills"): each file must still be the
    # one it hashed (a swapped or replaced still is refused), and a third-revision run must have hashed every expected
    # still. P's record lacks one still written after the hashing (TR3-reload-game); that is noted, not failed.
    expected = ["r01-%s-%s.png" % (i, kind) for i in ids for kind in ("up", "level", "game")]
    hashed = {s.get("name"): s for s in result.get("stills") or [] if isinstance(s, dict)}
    changed = []
    for n in expected:
        s, path = hashed.get(n), os.path.join(run, n)
        if s is not None and os.path.exists(path):
            with open(path, "rb") as f:
                if hashlib.sha256(f.read()).hexdigest() != s.get("sha256"):
                    changed.append(n)
    if changed:
        stills_problems.append("stills differ from the files the harness hashed: %s" % changed[:6])
    unhashed = [n for n in expected if n not in hashed]
    written = [c for c in result.get("checks", []) if c.get("name") == "r01: every still written"]
    # Only a run without the waiting still check (P) can have stills written after the hashing, and then only its last
    # shots: the unhashed stills must be the end of the timeline's screenshot order.
    shots = []
    if os.path.exists(os.path.join(run, "timeline.jsonl")):
        import json
        with open(os.path.join(run, "timeline.jsonl"), encoding="utf-8-sig") as f:
            for line in f:
                try:
                    e = json.loads(line)
                except ValueError:
                    continue
                if e.get("kind") == "screenshot":
                    shots.append(e.get("name"))
    late = not written and not v3 and bool(hashed) and bool(unhashed) and set(shots[-len(unhashed):]) == set(unhashed)
    if unhashed and not late:
        stills_problems.append("stills the harness did not hash: %s" % unhashed[:6])
    elif unhashed:
        stills_notes.append("stills written after the harness hashed the folder (its last shots; not checkable against its record): %s" % unhashed)
    if written:
        wd = written[0].get("data") or {}
        lost = wd.get("missingOrCorrupt", wd.get("missing"))
        if written[0].get("passed") is not True or wd.get("expected") != len(expected) or lost != []:
            stills_problems.append("harness still record incomplete or failed: passed %s, expected %s of %d, missing %s"
                                   % (written[0].get("passed"), wd.get("expected"), len(expected), lost))
    measured = {i: decodes[(i, "game")][1] for i in ids if (i, "game") in decodes}
    dark = sorted((v, i) for i, v in measured.items() if v < GAME_STILL_MIN_VISIBLE)
    if len(dark) > MAX_DARK_SHARE * len(ids):
        stills_problems.append("game-camera stills systematically dark: %d of %d below %s visible (recomputed from the pixels)" % (len(dark), len(ids), GAME_STILL_MIN_VISIBLE))
    stills_notes.append("game-camera stills, recomputed from the pixels: %d of %d, %d dark below %s visible%s: %s"
                        % (len(measured), len(ids), len(dark), GAME_STILL_MIN_VISIBLE, "" if stills_problems else " (individually dark: listed, not failed)",
                           ", ".join("%s %.3f" % (i, v) for v, i in dark) or "none"))
    vis = [c for c in result.get("checks", []) if c.get("name") in STILL_CHECKS]
    if v3:
        vis = [c for c in vis if c["name"] == "r01: game-camera stills usable"]   # the legacy record does not stand in
        if vis and vis[0].get("passed") is not (len(dark) <= MAX_DARK_SHARE * len(ids)):
            stills_problems.append("the harness's own stills verdict (passed %s) disagrees with the pixels" % vis[0].get("passed"))
    if vis:
        # The harness measured the frame it rendered; the file must show the same darkness.
        data_v = vis[0].get("data") or {}
        stored = {}
        for entry in data_v.get("all") or [{"name": d.split()[0], "visibleFraction": float(d.split()[1])} for d in data_v.get("dark") or []]:
            stored[entry["name"][len("r01-"):-len("-game")]] = entry["visibleFraction"]
        disagree = [i for i in measured if i in stored and abs(stored[i] - measured[i]) > VISIBILITY_TOLERANCE]
        listed_dark = {d.split()[0][len("r01-"):-len("-game")] for d in data_v.get("dark") or []}
        # A current record ("usable") carries every still's value; it must cover every game still and its dark list must be
        # exactly the stills below the threshold by its own values. A legacy record lists only the dark stills.
        if vis[0]["name"] == "r01: game-camera stills usable":
            if set(stored) != set(ids) or not data_v.get("all"):
                stills_problems.append("harness visibility record covers %d of %d game stills" % (len(set(stored) & set(ids)), len(ids)))
            elif listed_dark != {i for i, v in stored.items() if v < GAME_STILL_MIN_VISIBLE}:
                stills_problems.append("harness dark list does not match its own per-still values")
        if data_v.get("measured", data_v.get("stills")) != len(ids):
            stills_problems.append("harness says %s game stills measured, %d expected" % (data_v.get("measured", data_v.get("stills")), len(ids)))
        # Against the pixels: a still the pixels show dark must be listed, and a listed still must be dark by the pixels,
        # unless the record's own value for it lies on the other side of the threshold within the frame-to-file tolerance.
        for i, px in measured.items():
            st = stored.get(i)
            close = st is not None and abs(st - px) <= VISIBILITY_TOLERANCE
            if i not in listed_dark and px < GAME_STILL_MIN_VISIBLE and not (close and st >= GAME_STILL_MIN_VISIBLE):
                disagree.append(i)
            if i in listed_dark and px >= GAME_STILL_MIN_VISIBLE and not (close and st < GAME_STILL_MIN_VISIBLE):
                disagree.append(i)
        disagree = sorted(set(disagree))
        if disagree:
            stills_problems.append("harness visibility disagrees with the pixels for %s" % disagree[:6])
        record_ok = not disagree and not any(x.startswith("harness") for x in stills_problems)
        stills_notes.append("harness record (%s): %d listed dark; %s" % (vis[0]["name"], len(data_v.get("dark") or []), "agrees with the pixels" if record_ok else "REFUSED (above)"))
    elif not v3:
        stills_notes.append("harness record: none (the run predates the in-harness visibility check)")

    failed = [c["name"] for c in result.get("checks", []) if not c.get("passed")]
    notes.append("harness verdict: status %s; failed checks: %s" % (result.get("status"), failed or "none"))
    return problems, notes, stills_problems, stills_notes, len(points), len(routes)


def main(run, out=None):
    problems, notes, stills_problems, stills_notes, n_points, n_routes = validate(run)
    name = os.path.basename(run.rstrip("/\\"))
    fail_if(problems, "points run %s (numerical evidence incomplete)" % name)
    lines = ["run %s" % name,
             "NUMERICAL EVIDENCE: COMPLETE",
             "PASS every planned point (%d) and route (%d) measured, every reading present" % (n_points, n_routes),
             "PASS instrument controls read as designed", "PASS reload repeat complete and reproduced", "PASS no render-probe errors"] + notes
    if stills_problems:
        lines += ["STILLS: UNUSABLE (the numbers above stand; the stills cannot illustrate them)"] + ["FAIL " + x for x in stills_problems] + stills_notes
    else:
        lines += ["STILLS: USABLE", "PASS up/level/game still present as a complete PNG for every measured point"] + stills_notes
    print("\n".join(lines))
    if out:
        with open(out, "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")
    fail_if(stills_problems, "points run %s (numerical evidence complete; stills unusable)" % name)


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
