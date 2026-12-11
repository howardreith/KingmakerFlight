"""Negative self-test for the KF-RESEARCH-01 analysis scripts: each copies a real run's JSON into a temporary folder,
damages it in one way, and requires the script to refuse it deliberately (exit 1 with its "FAILED:" report; a crash does
not count). The unmodified copy must pass.

Usage: python -I selftest.py <points-run-dir> <corrected-survey-run-dir>

Stills are hard-linked, not copied; the temporary folders are removed afterwards. Nothing in the run folders changes.
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))


def r01(rr):
    return next(s["r01"] for s in rr["stages"] if s.get("label") == "r01")


def staged(src, mutate, files):
    tmp = tempfile.mkdtemp(prefix="r01-selftest-")
    for f in os.listdir(src):
        path = os.path.join(src, f)
        if f.endswith(".png"):
            os.link(path, os.path.join(tmp, f))
        elif f.endswith(".json"):
            shutil.copy(path, tmp)
    data = {f: json.load(open(os.path.join(tmp, f), encoding="utf-8-sig")) for f in files}
    mutate(data, tmp)
    for f, v in data.items():
        if v is not None:
            with open(os.path.join(tmp, f), "w", encoding="utf-8") as h:
                json.dump(v, h)
    return tmp


def run(script, args):
    """0 for success; 1 only for a deliberate refusal (the scripts' 'FAILED:' report); 2 for anything else, such as a crash,
    which a negative case must not count as a refusal."""
    r = subprocess.run([sys.executable, "-I", "-B", os.path.join(HERE, script)] + args, capture_output=True, text=True)
    if r.returncode == 0:
        return 0
    return 1 if r.returncode == 1 and r.stderr.startswith("FAILED:") else 2


def main(points_run, survey_run):
    out_tmp = tempfile.mkdtemp(prefix="r01-selftest-out-")
    results = []

    def points(name, mutate, expect):
        tmp = staged(points_run, mutate, ["r01-points.json", "runtime-result.json"])
        try:
            code = run("validate_points.py", [tmp])
        finally:
            shutil.rmtree(tmp, ignore_errors=True)
        results.append((name, expect, code))

    def survey(name, script, mutate, expect, files=("runtime-result.json",)):
        tmp = staged(survey_run, mutate, list(files))
        try:
            code = run(script, [tmp, out_tmp])
        finally:
            shutil.rmtree(tmp, ignore_errors=True)
        results.append((name, expect, code))

    def strip(ids):
        def m(d, _):
            d["r01-points.json"] = [{"id": p["id"], "route": p.get("route")} if p["id"] in ids else p for p in d["r01-points.json"]]
        return m

    def drop_render(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "TV1":
                del p["renderUp"]

    def fake_controls(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "CTRL-synthetic":
                p["dormant"] = {"passed": True}

    def no_areas(d, _):
        r01(d["runtime-result.json"])["areas"] = []

    def reload_failed(d, _):
        r01(d["runtime-result.json"])["reload"]["back"]["loaded"] = False

    def drop_repeat(d, _):
        r01(d["runtime-result.json"])["reload"]["points"] = []

    def drop_area(d, tmp):
        rec = r01(d["runtime-result.json"])
        rec["surveyed"] = [a for a in rec["surveyed"] if a["area"] != "VordakaiTombLevel2"]
        for f in ("r01-survey-VordakaiTombLevel2.json", "r01-dormant-VordakaiTombLevel2.json"):
            if os.path.exists(os.path.join(tmp, f)):
                os.remove(os.path.join(tmp, f))

    def drop_render_height(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "PA3":
                del p["renderUp"]["y"]

    def drop_area_everywhere(d, tmp):
        drop_area(d, tmp)
        inv = d["r01-inventory.json"]
        inv["surveyTargets"] = [t for t in inv["surveyTargets"] if t["area"] != "VordakaiTombLevel2"]

    def empty_grids(d, tmp):
        for a in r01(d["runtime-result.json"])["surveyed"]:
            path = os.path.join(tmp, "r01-survey-%s.json" % a["area"])
            g = json.load(open(path, encoding="utf-8-sig"))
            g["grid"] = []
            with open(path, "w", encoding="utf-8") as h:
                json.dump(g, h)

    def fail_controls(d, _):
        r01(d["runtime-result.json"])["dormantControls"] = {"passed": True}

    points("points: unmodified", lambda d, t: None, 0)
    points("points: PA1 and R-PA reduced to ids", strip({"PA1", "R-PA"}), 1)
    points("points: TV1 render-up absent", drop_render, 1)
    points("points: dormant controls replaced by a passed flag", fake_controls, 1)
    points("points: area records removed", no_areas, 1)
    points("points: reload transition failed", reload_failed, 1)
    points("points: repeat measurements removed", drop_repeat, 1)
    points("points: PA3 render-up height removed", drop_render_height, 1)
    survey("survey tables: unmodified", "survey_tables.py", lambda d, t: None, 0)
    survey("survey tables: one area dropped from record and files", "survey_tables.py", drop_area, 1)
    survey("dormant tables: unmodified", "dormant_tables.py", lambda d, t: None, 0)
    survey("dormant tables: one area dropped", "dormant_tables.py", drop_area, 1)
    survey("dormant tables: controls replaced by a passed flag", "dormant_tables.py", fail_controls, 1)
    survey("survey tables: area removed from inventory, record and files (manifest intact)", "survey_tables.py", drop_area_everywhere, 1,
           ("runtime-result.json", "r01-inventory.json"))
    survey("survey tables: grids emptied, counts kept", "survey_tables.py", empty_grids, 1)
    survey("dormant tables: grids emptied, counts kept", "dormant_tables.py", empty_grids, 1)
    shutil.rmtree(out_tmp, ignore_errors=True)

    bad = [r for r in results if r[2] != r[1]]
    for name, expect, code in results:
        print("%s %s (result %d, expected %d)" % ("PASS" if code == expect else "FAIL", name, code, expect))
    negatives = sum(1 for r in results if r[1] == 1)
    print("RESULT total=%d passed=%d failed=%d (%d damaged runs refused, %d unmodified baselines)" % (
        len(results), len(results) - len(bad), len(bad), negatives, len(results) - negatives))
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
