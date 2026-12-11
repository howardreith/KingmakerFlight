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
