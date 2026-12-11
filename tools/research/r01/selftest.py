"""Negative self-test for the KF-RESEARCH-01 analysis scripts: each copies a real run's JSON into a temporary folder,
damages it in one way, and requires the script to refuse it (exit 1). The unmodified copy must pass.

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
    return subprocess.run([sys.executable, "-I", "-B", os.path.join(HERE, script)] + args, capture_output=True, text=True).returncode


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

    def survey(name, script, mutate, expect):
        tmp = staged(survey_run, mutate, ["runtime-result.json"])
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

    def fail_controls(d, _):
        r01(d["runtime-result.json"])["dormantControls"] = {"passed": True}

    points("points: unmodified", lambda d, t: None, 0)
    points("points: PA1 and R-PA reduced to ids", strip({"PA1", "R-PA"}), 1)
    points("points: TV1 render-up absent", drop_render, 1)
    points("points: dormant controls replaced by a passed flag", fake_controls, 1)
    points("points: area records removed", no_areas, 1)
    points("points: reload transition failed", reload_failed, 1)
    points("points: repeat measurements removed", drop_repeat, 1)
    survey("survey tables: unmodified", "survey_tables.py", lambda d, t: None, 0)
    survey("survey tables: one area dropped from record and files", "survey_tables.py", drop_area, 1)
    survey("dormant tables: unmodified", "dormant_tables.py", lambda d, t: None, 0)
    survey("dormant tables: one area dropped", "dormant_tables.py", drop_area, 1)
    survey("dormant tables: controls replaced by a passed flag", "dormant_tables.py", fail_controls, 1)
    shutil.rmtree(out_tmp, ignore_errors=True)

    bad = [r for r in results if (r[2] == 0) != (r[1] == 0)]
    for name, expect, code in results:
        print("%s %s (exit %d)" % ("PASS" if (code == 0) == (expect == 0) else "FAIL", name, code))
    print("RESULT total=%d passed=%d failed=%d" % (len(results), len(results) - len(bad), len(bad)))
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
