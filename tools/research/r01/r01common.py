"""Shared helpers for the KF-RESEARCH-01 offline analysis (standard library only).

Every script fails loudly (exit status 1, with the list of problems) instead of producing a partial result: a missing
area, point, label, control, repeat or file is an error, never a silently smaller table.
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
POINTS_SOURCE = os.path.join(REPO, "tools", "RuntimeHarness", "CeilingPoints.cs")

# Scene helpers that are not structure: camera/visual helper layers (2 Ignore Raycast, 4 Water - camera blocks,
# 11, 13, 16, 18 LightProbeObstacle, 20, 22 CameraOnly) and helper names. One definition for every table.
HELPER_RE = re.compile(r"\|L(4|18|22|2|11|13|16|20)\||Camera|Black_Plane|Fog|LightProbe")
# Ambient critters: physics bodies that are not UnitEntityViews (layer 9 Unit or a Critter name).
CRITTER_RE = re.compile(r"\|L9\||Critter")


def load_json(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def r01_record(run):
    result = load_json(os.path.join(run, "runtime-result.json"))
    for stage in result.get("stages", []):
        if stage.get("label") == "r01":
            return result, stage["r01"]
    raise SystemExit("no r01 stage in %s" % run)


def planned_points():
    """Point and route ids from the harness's own sample set (the source of truth for what a run must contain)."""
    text = open(POINTS_SOURCE, encoding="utf-8").read()
    points = re.findall(r'new CeilingPoint\("([^"]+)"', text)
    routes = re.findall(r'new CeilingRoute\("([^"]+)"', text)
    repeat = [m.group(1) for m in re.finditer(r'new CeilingPoint\("([^"]+)"[^\n]*?,\s*true\)', text)]
    control = re.search(r'ControlPointId = "([^"]+)"', text).group(1)
    if len(points) != len(set(points)):
        raise SystemExit("duplicate point ids in CeilingPoints.cs")
    return points, routes, repeat, control


def fail_if(problems, what):
    if problems:
        print("FAILED: %s" % what, file=sys.stderr)
        for p in problems:
            print("  - " + p, file=sys.stderr)
        sys.exit(1)


def classify_name(name):
    if name is None:
        return None
    if HELPER_RE.search(name):
        return "helper"
    if CRITTER_RE.search(name):
        return "critter"
    return "structural"


def check_passed(result, name):
    return any(c.get("name") == name and c.get("passed") for c in result.get("checks", []))


def survey_areas(run):
    """The surveyed areas of a survey run, judged against an independent expectation: the fixture's area
    (r01-environment.json) plus every inventory survey target (r01-inventory.json). Returns (areas, problems); every
    expected area must be recorded once, sampled (status "sampled" where recorded, gridSamples > 0) and have its file."""
    result, r01 = r01_record(run)
    problems = []
    if not check_passed(result, "r01: area inventory recorded"):
        problems.append("inventory check missing or failed")
    env_path, inv_path = os.path.join(run, "r01-environment.json"), os.path.join(run, "r01-inventory.json")
    if not os.path.exists(env_path) or not os.path.exists(inv_path):
        return [], problems + ["environment or inventory file missing"]
    expected = [load_json(env_path).get("area")] + [t["area"] for t in load_json(inv_path).get("surveyTargets", [])]
    manifest_path = os.path.join(run, "r01-survey-manifest.json")
    if os.path.exists(manifest_path):
        # A second, independent expectation written at the start of the run: "<group>:<area>" (the fixture as "fixture:<area>").
        listed = [e.split(":", 1)[1] for e in load_json(manifest_path).get("expected", [])]
        if sorted(listed) != sorted(expected):
            problems.append("inventory/environment and manifest disagree on the expected areas: %s" % sorted(set(listed) ^ set(expected)))
    areas = r01.get("surveyed") or []
    recorded = [a.get("area") for a in areas]
    for name in expected:
        if recorded.count(name) != 1:
            problems.append("%s: expected once, recorded %d times" % (name, recorded.count(name)))
    for name in recorded:
        if name not in expected:
            problems.append("%s: recorded but not expected" % name)
    for a in areas:
        if "status" in a and a["status"] != "sampled":
            problems.append("%s: status %s" % (a.get("area"), a.get("status")))
        if not a.get("gridSamples"):
            problems.append("%s: no grid samples recorded" % a.get("area"))
        path = os.path.join(run, "r01-survey-%s.json" % a.get("area"))
        if not os.path.exists(path):
            problems.append("%s: survey file missing" % a.get("area"))
        elif len(load_json(path).get("grid") or []) != a.get("gridSamples"):
            problems.append("%s: grid rows do not match the recorded %s samples" % (a.get("area"), a.get("gridSamples")))
    return areas, problems


# Grid column 17 (floorSource) exists from the third harness revision on. Earlier runs did not record it, but the harness
# fell back to the navmesh height only when the placement-mask ray found nothing, and then stored floorY = navY exactly:
# a legacy row whose floor differs from navY took the mask floor; a row whose floor equals navY may be a fallback.
FLOOR_SOURCES = ("mask", "nav", "possible-nav")


def floor_source(row):
    """'mask', 'nav' (recorded fallback) or 'possible-nav' (legacy row with floorY == navY, which every fallback has)."""
    if len(row) >= 17:
        if row[16] not in ("mask", "nav"):
            raise ValueError("unknown floorSource %r" % (row[16],))
        return row[16]
    return "possible-nav" if row[3] == row[2] else "mask"


PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


def still_problem(path):
    """None for a complete PNG (signature and closing IEND chunk); otherwise why it is unusable as evidence."""
    if not os.path.exists(path) or os.path.getsize(path) < 20:
        return "missing or empty"
    with open(path, "rb") as f:
        head = f.read(8)
        f.seek(-8, os.SEEK_END)
        tail = f.read(8)
    if head != PNG_SIGNATURE or tail[:4] != b"IEND":
        return "corrupt or incomplete PNG"
    return None
