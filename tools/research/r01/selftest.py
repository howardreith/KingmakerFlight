"""Negative self-test for the KF-RESEARCH-01 analysis scripts: each copies a real run's JSON into a temporary folder,
damages it in one way, and requires the script to refuse it deliberately (exit 1 with its "FAILED:" report; a crash does
not count). The unmodified copy must pass.

Usage: python -I selftest.py <points-run-dir> <corrected-survey-run-dir>

Stills are hard-linked, not copied (a case that damages a still unlinks it first and writes a new file); the temporary
folders are removed afterwards. Nothing in the run folders changes.

A points run that predates the harness's scene signature and floor source (P') is first upgraded to that format for the
"full capture" cases (floor source from its recorded ground hit, the signature from its scene objects over each column,
and the harness's reload verdict set to agree) and then damaged; a run that records them natively (the final run) is
damaged as it is. Likewise a survey run without a floor-source column gets one where floorY == navY, and the darkness
cases edit whichever game-still record the run carries.
"""
import json
import os
import struct
import zlib
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, HERE)
from r01common import _png_parts, _rows, decoded  # noqa: E402


def r01(rr):
    return next(s["r01"] for s in rr["stages"] if s.get("label") == "r01")


def staged(src, mutate, files):
    tmp = tempfile.mkdtemp(prefix="r01-selftest-")
    for f in os.listdir(src):
        path = os.path.join(src, f)
        if f.endswith(".png"):
            os.link(path, os.path.join(tmp, f))
        elif f.endswith(".json") or f.endswith(".jsonl"):
            shutil.copy(path, tmp)
    data = {f: json.load(open(os.path.join(tmp, f), encoding="utf-8-sig")) for f in files}
    mutate(data, tmp)
    for f, v in data.items():
        if v is not None and not (f.endswith("manifest.json") and not os.path.exists(os.path.join(tmp, f))):
            with open(os.path.join(tmp, f), "w", encoding="utf-8") as h:
                json.dump(v, h)
    return tmp


def run(script, args, must=None):
    """0 for success; 1 only for a deliberate refusal (the scripts' 'FAILED:' report, whose header must contain `must`
    when given); 2 for anything else, such as a crash, which a negative case must not count as a refusal."""
    r = subprocess.run([sys.executable, "-I", "-B", os.path.join(HERE, script)] + args, capture_output=True, text=True)
    if r.returncode == 0:
        return 0, ""
    lines = r.stderr.splitlines()
    reason = " / ".join(line.strip() for line in lines[1:3])
    if r.returncode == 1 and r.stderr.startswith("FAILED:") and (must is None or must in lines[0]):
        return 1, reason
    return 2, (lines[:1] if must else r.stderr.strip().splitlines()[-1:])


def sync_timeline(tmp, result, measurements=None):
    """Rewrite the timeline's check log (and, given measurements, its per-point readings) from the edited records."""
    path = os.path.join(tmp, "timeline.jsonl")
    if not os.path.exists(path):
        return
    drop = {"check"} | ({"r01-point"} if measurements is not None else set())
    with open(path, encoding="utf-8-sig") as f:
        lines = [x for x in f if x.strip() and json.loads(x).get("kind") not in drop]
    lines += [json.dumps({"name": c["name"], "passed": c["passed"], "data": c.get("data"), "kind": "check"}) + "\n" for c in result["checks"]]
    for q in measurements or []:
        lines.append(json.dumps({"id": q.get("id"), "probeA": q.get("probeA"), "probeB": q.get("probeB"), "down": q.get("downFirstAboveY"),
                                 "column": q.get("columnClearTo"), "kind": "r01-point"}) + "\n")
    with open(path, "w", encoding="utf-8") as f:
        f.writelines(lines)


def main(points_run, survey_run):
    out_tmp = tempfile.mkdtemp(prefix="r01-selftest-out-")
    # The cases reuse one run's stills (hard links): decoded pixels are cached by each file's exact bytes.
    pixel_cache = tempfile.mkdtemp(prefix="r01-selftest-pixels-")
    os.environ["R01_PIXEL_CACHE"] = pixel_cache
    results = []

    ALL_COPIES = ("points", "manifest", "checks", "readings")

    def points(name, mutate, expect, sync=ALL_COPIES, must=None):
        """A damaged copy of the points run. The run keeps second copies: the runtime record's points, the manifest's
        reload measurements, and the timeline's checks and per-point readings. Each copy not named in `sync` is left as
        the run wrote it (the case is about it); the others are kept equal to the edited records, so the case is refused
        for its own reason."""
        sync = ALL_COPIES if sync is True else () if sync is False else sync
        files = ["r01-points.json", "runtime-result.json"] + (["r01-points-manifest.json"] if os.path.exists(os.path.join(points_run, "r01-points-manifest.json")) else [])

        def m(d, tmp):
            mutate(d, tmp)
            rec = r01(d["runtime-result.json"])
            if "points" in sync and isinstance(rec.get("points"), list):
                rec["points"] = d["r01-points.json"]
            if "manifest" in sync and d.get("r01-points-manifest.json") is not None and os.path.exists(os.path.join(tmp, "r01-points-manifest.json")):
                d["r01-points-manifest.json"]["reload"]["points"] = rec["reload"]["points"]
            if "checks" in sync:
                measured = None
                if "readings" in sync:
                    measured = [q for q in d["r01-points.json"] if isinstance(q, dict) and not q.get("route") and not str(q.get("id")).startswith("CTRL")]
                    measured += rec.get("reload", {}).get("points") or []
                sync_timeline(tmp, d["runtime-result.json"], measured)
        tmp = staged(points_run, m, files)
        try:
            code = run("validate_points.py", [tmp], must)
        finally:
            shutil.rmtree(tmp, ignore_errors=True)
        results.append((name, expect) + code)

    def survey(name, script, mutate, expect, files=("runtime-result.json",), sync=True):
        """A damaged copy of the survey run; the timeline's check log is kept equal to the edited checks unless the case
        is about it (the survey manifest is a witness and is never synced)."""
        def m(d, tmp):
            mutate(d, tmp)
            if sync:
                sync_timeline(tmp, d["runtime-result.json"])
        tmp = staged(survey_run, m, list(files))
        try:
            code = run(script, [tmp, out_tmp])
        finally:
            shutil.rmtree(tmp, ignore_errors=True)
        results.append((name, expect) + code)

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

    def edit_json(tmp, name, change):
        path = os.path.join(tmp, name)
        v = json.load(open(path, encoding="utf-8-sig"))
        change(v)
        with open(path, "w", encoding="utf-8") as h:
            json.dump(v, h)

    # ---- dormant evidence reconciliation
    def drop_dormant_object(d, tmp):
        # Remove the largest room ceiling plane from the dormant file; the survey grid keeps its intersections.
        edit_json(tmp, "r01-dormant-VordakaiTombLevel2.json",
                  lambda v: v["objects"].remove(max((o for o in v["objects"] if "/Ceilings/" in o["path"]), key=lambda o: o["cells"])))

    def wrong_area(d, tmp):
        edit_json(tmp, "r01-dormant-CapitalTavern_Indoor.json", lambda v: v.__setitem__("area", "OlegsTradingPost"))

    def wrong_cells(d, tmp):
        edit_json(tmp, "r01-dormant-CapitalTavern_Indoor.json", lambda v: v.__setitem__("cells", v["cells"] - 1))

    def inflate_object(d, tmp):
        # Same total, wrong attribution: one object loses a cell, another claims it.
        def change(v):
            v["objects"][0]["cells"] -= 1
            v["objects"][-1]["cells"] += 1
        edit_json(tmp, "r01-dormant-IrovettiPalace.json", change)

    # ---- floor source (third harness revision format)
    def with_floor_source(defect=None):
        """A legacy run (no floorSource column) first gets one as the harness would write it: 'nav' exactly where
        floorY == navY (the 38 possible fallbacks), 'mask' elsewhere, with the per-area count recorded; a run that records
        the column natively keeps its own. A defect then damages the copy of the area with the most fallbacks."""
        def m(d, tmp):
            surveyed = r01(d["runtime-result.json"])["surveyed"]
            docs = {a["area"]: json.load(open(os.path.join(tmp, "r01-survey-%s.json" % a["area"]), encoding="utf-8-sig"))
                    for a in surveyed}
            def fallbacks(v):
                cols = v["gridColumns"].split(",")
                if "floorSource" in cols:
                    i = cols.index("floorSource")
                    return sum(1 for row in v["grid"] if row[i] == "nav")
                return sum(1 for row in v["grid"] if row[3] == row[2])
            target = max(docs, key=lambda a: fallbacks(docs[a]))
            assert fallbacks(docs[target]) > 0, "no area with a navmesh fallback to damage"
            for a in surveyed:
                def change(v, area=a["area"], rec=a):
                    cols = v["gridColumns"].split(",")
                    if "floorSource" not in cols:
                        v["gridColumns"] += ",floorSource"
                        rec["gridColumns"] = v["gridColumns"]
                        for row in v["grid"]:
                            row.append("nav" if row[3] == row[2] else "mask")
                        cols.append("floorSource")
                        v["floorFromNavmesh"] = rec["floorFromNavmesh"] = sum(1 for row in v["grid"] if row[-1] == "nav")
                    fs = cols.index("floorSource")
                    if area != target:
                        return
                    if defect == "count":
                        v["floorFromNavmesh"] += 1
                    if defect == "row":
                        v["grid"][5].pop()
                    if defect == "record":
                        # The file and its rows say no fallback; the runtime record keeps its count.
                        for row in v["grid"]:
                            row[fs] = "mask"
                        v["floorFromNavmesh"] = 0
                    if defect == "impossible":
                        row = next(r for r in v["grid"] if r[3] != r[2])
                        row[fs] = "nav"
                        v["floorFromNavmesh"] += 1
                edit_json(tmp, "r01-survey-%s.json" % a["area"], change)
        return m

    def drop_palace_class(d, tmp):
        # The palace main part's indoor class removed from its survey file only.
        def change(v):
            for l in v["localMapAreas"]:
                if l["part"] == "IrovettiPalace":
                    del l["indoor"]
        edit_json(tmp, "r01-survey-IrovettiPalace.json", change)

    def clear_palace_part(d, tmp):
        def change(v):
            for row in v["grid"]:
                if row[4] == "IrovettiPalace":
                    row[4] = None
        edit_json(tmp, "r01-survey-IrovettiPalace.json", change)

    def flatten_cubes(d, tmp):
        # The throne room's light cubes made "flat" by editing only their worldY copy, not their box.
        def change(v):
            for o in v["objects"]:
                if o["path"].startswith("LIGHT_SETUP"):
                    o["worldY"] = [o["worldY"][0], o["worldY"][0]]
        edit_json(tmp, "r01-dormant-JamandisMansionThroneroom.json", change)

    # ---- reload repeat
    def drop_reload_render(d, _):
        del r01(d["runtime-result.json"])["reload"]["points"][0]["renderUp"]

    def hollow_reload_offsets(d, _):
        p = r01(d["runtime-result.json"])["reload"]["points"][0]
        p["offsets"] = [{} for _ in p["offsets"]]
        p["placementFromAltitude"] = [{} for _ in p["placementFromAltitude"]]

    def drop_reload_dormant(d, _):
        del r01(d["runtime-result.json"])["reload"]["points"][0]["dormantColumn"]

    def drop_first_dormant(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "TR1":
                del p["dormantColumn"]

    def empty_down_lists(d, _):
        # Both TR1 measurements' downward ray lists emptied alike, so the repeat still "matches".
        for p in d["r01-points.json"] + r01(d["runtime-result.json"])["reload"]["points"]:
            if p["id"] in ("TR1", "TR1-reload"):
                p["downAll"] = []

    def drop_down_lists(d, _):
        for p in d["r01-points.json"] + r01(d["runtime-result.json"])["reload"]["points"]:
            if p["id"] in ("TR1", "TR1-reload"):
                del p["downAll"]

    def hollow_dormant(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "PA1":
                p["dormantColumn"] = {}

    def inband_without_height(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "PA1":
                del p["dormantColumn"]["inBand"][0]["worldY"]

    def null_inband_height(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "PA1":
                p["dormantColumn"]["inBand"][0]["worldY"] = [None, None]

    def drop_control_removal(d, _):
        for p in d["r01-points.json"]:
            if p["id"] == "CTRL-synthetic":
                del p["afterRemoval"]

    def shift_reload_render_down(d, _):
        p = r01(d["runtime-result.json"])["reload"]["points"][0]
        p["renderDown"]["y"] += 10
        p["renderDown"]["distance"] -= 10

    def signature(p):
        """Annotate a legacy column as the harness would (unitAttached by the path hints; P' records no box, so a
        degenerate one is built from worldY on the column) and return its scene signature."""
        hints = ("[cross-area objects]", "[dynamic objects]", "ClothCollider", "Ragdoll", "UMA_")
        out = []
        for o in (p.get("dormantColumn") or {}).get("inBand") or []:
            o["unitAttached"] = any(h in o["path"] for h in hints) or o["kind"] == "SkinnedMeshRenderer" or o["layer"].split(":")[0] in ("9", "16", "17")
            if "worldMin" not in o:
                x, z = p["xyz"][0], p["xyz"][2]   # a vertical segment in the column, inside the harness's inclusion bounds
                o["worldMin"], o["worldMax"] = [x, o["worldY"][0], z], [x, o["worldY"][1], z]
            if o["unitAttached"]:
                continue
            out.append("%s|%s|%s|%s" % (o["path"], o["kind"], json.dumps(o["worldMin"]), json.dumps(o["worldMax"])))
        return sorted(out)

    def upgrade(d, tmp):
        rec = r01(d["runtime-result.json"])
        native = False
        for p in d["r01-points.json"] + rec["reload"]["points"]:
            if p.get("route") or p["id"].startswith("CTRL"):
                continue
            if "sceneSignature" in p["dormantColumn"]:
                native = True     # a full capture already: keep its own fields and its own reload verdict
                continue
            p["floorSource"] = "mask" if p.get("groundBelowFromPoint") is not None else "nav"
            p["dormantColumn"]["sceneSignature"] = signature(p)
            p["dormantColumn"]["sceneInBandCount"] = len(p["dormantColumn"]["sceneSignature"])
        if native:
            return
        for c in d["runtime-result.json"]["checks"]:
            if c["name"] == "r01: reload repeat reproduced":
                c["passed"] = True
            if c["name"] == "r01: game-camera stills show the scene":
                # A third-revision run carries the current record, with every still's value (here from its pixels).
                names = sorted(f[:-len(".png")] for f in os.listdir(tmp) if f.endswith("-game.png"))
                values = {n: round(decoded(os.path.join(tmp, n + ".png"))[1], 3) for n in names}
                c["name"] = "r01: game-camera stills usable"
                c["passed"] = True
                c["data"] = {"stills": len(names), "measured": len(names), "threshold": 0.25, "maxDarkShare": 0.25,
                             "systematicallyDark": False, "dark": ["%s %s" % (n, v) for n, v in values.items() if v < 0.25],
                             "all": [{"name": n, "visibleFraction": v} for n, v in values.items()]}

    def full(extra=None):
        def m(d, tmp):
            upgrade(d, tmp)
            if extra:
                extra(d, tmp)
        return m

    def raise_reload_height(d, _):
        # One scene object's listed height over TR3's reload moved 1,000 m up; its box and the signature kept.
        p = next(q for q in r01(d["runtime-result.json"])["reload"]["points"] if q["id"] == "TR3-reload")
        o = next(o for o in p["dormantColumn"]["inBand"] if not o.get("unitAttached"))
        o["worldY"] = [o["worldY"][0] + 1000, o["worldY"][1] + 1000]

    def raise_unit_height(d, _):
        # A unit-attached entry's listed height over TR1's reload moved 1,000 m up; its box kept.
        p = next(q for q in r01(d["runtime-result.json"])["reload"]["points"] if q["id"] == "TR1-reload")
        o = next(o for o in p["dormantColumn"]["inBand"] if o.get("unitAttached"))
        o["worldY"] = [o["worldY"][0] + 1000, o["worldY"][1] + 1000]

    def render_height_without_hit(d, _):
        p = next(q for q in d["r01-points.json"] if q["id"] == "TV3")
        assert p["renderUp"]["distance"] is None
        p["renderUp"]["y"] = 3.0

    def control_render_distance_dropped(d, _):
        next(q for q in d["r01-points.json"] if q["id"] == "CTRL-synthetic")["box"]["renderUp"]["distance"] = None

    def swap_up_level(d, tmp):
        ids = sorted(f[len("r01-"):-len("-up.png")] for f in os.listdir(tmp) if f.endswith("-up.png"))
        for i in ids:
            up, level = (open(os.path.join(tmp, "r01-%s-%s.png" % (i, k)), "rb").read() for k in ("up", "level"))
            replace_still(tmp, "r01-%s-up.png" % i, level)
            replace_still(tmp, "r01-%s-level.png" % i, up)

    def written_record_name_only(d, _):
        for c in d["runtime-result.json"]["checks"]:
            if c["name"] == "r01: every still written":
                c["data"] = {}

    def otp_parts_dropped_class_flipped(d, tmp):
        rec = next(a for a in r01(d["runtime-result.json"])["surveyed"] if a["area"] == "OlegsTradingPost")
        del rec["localMapAreas"]

        def change(v):
            for l in v["localMapAreas"]:
                if l["part"] == "OTP_SecondFloor":
                    l["indoor"] = False
        edit_json(tmp, "r01-survey-OlegsTradingPost.json", change)

    def header_swapped_otp_relabelled(d, tmp):
        def change(v):
            cols = v["gridColumns"].split(",")
            cols[0], cols[2] = cols[2], cols[0]
            v["gridColumns"] = ",".join(cols)
            for row in v["grid"]:
                if row[4] in ("OTP_FirstFloor", "OTP_SecondFloor"):
                    row[4] = "OlegsTradingPost"
        edit_json(tmp, "r01-survey-OlegsTradingPost.json", change)

    def copy_tv4_render_to_tv3(d, _):
        # TV4's genuine render readings given to TV3 (same floor) in the points file only.
        pts = {q["id"]: q for q in d["r01-points.json"]}
        for k in ("renderUp", "renderDown"):
            pts["TV3"][k] = json.loads(json.dumps(pts["TV4"][k]))

    def move_unit_box_with_height(d, _):
        p = next(q for q in r01(d["runtime-result.json"])["reload"]["points"] if q["id"] == "TR1-reload")
        o = next(o for o in p["dormantColumn"]["inBand"] if o.get("unitAttached"))
        o["worldY"] = [y + 1000 for y in o["worldY"]]
        o["worldMin"][1] += 1000
        o["worldMax"][1] += 1000

    def swap_tv1_unhashed(d, tmp):
        names = ("r01-TV1-up.png", "r01-TV1-level.png")
        d["runtime-result.json"]["stills"] = [s for s in d["runtime-result.json"]["stills"] if s["name"] not in names]
        up, level = (open(os.path.join(tmp, n), "rb").read() for n in names)
        replace_still(tmp, names[0], level)
        replace_still(tmp, names[1], up)

    def drop_dormant_controls(d, _):
        del next(q for q in d["r01-points.json"] if q["id"] == "CTRL-synthetic")["dormant"]

    def stills_verdict_failed(d, _):
        for c in d["runtime-result.json"]["checks"]:
            if c["name"] == "r01: game-camera stills usable":
                c["passed"] = False

    def otp_class_flipped_both(d, tmp):
        rec = next(a for a in r01(d["runtime-result.json"])["surveyed"] if a["area"] == "OlegsTradingPost")
        for l in rec["localMapAreas"]:
            if l["part"] == "OTP_SecondFloor":
                l["indoor"] = False

        def change(v):
            for l in v["localMapAreas"]:
                if l["part"] == "OTP_SecondFloor":
                    l["indoor"] = False
        edit_json(tmp, "r01-survey-OlegsTradingPost.json", change)

    def no_copy_tv4_to_tv3(d, _):
        del r01(d["runtime-result.json"])["points"]
        pts = {q["id"]: q for q in d["r01-points.json"]}
        for k in ("renderUp", "renderDown"):
            pts["TV3"][k] = json.loads(json.dumps(pts["TV4"][k]))

    def tv3_column_clear(d, _):
        # A stale capsule reading: TV3 said clear through 12 m while its first block at 4 m is kept.
        p = next(q for q in d["r01-points.json"] if q["id"] == "TV3")
        p["columnClearTo"] = 12.0

    def reload_unit_box_down(d, _):
        # A unit box over TR1's reload moved 0.5 m down (still in the column) in the runtime record only.
        p = next(q for q in r01(d["runtime-result.json"])["reload"]["points"] if q["id"] == "TR1-reload")
        band = p["dormantColumn"]["inBand"]
        o = next((o for o in band if o.get("unitAttached")), band[0])   # P' records no unitAttached: any entry
        o["worldY"] = [y - 0.5 for y in o["worldY"]]
        if "worldMin" in o:
            o["worldMin"][1] -= 0.5
            o["worldMax"][1] -= 0.5

    def late_stills_forged(d, tmp):
        # The last shots' hashes and the waiting still check removed (the timeline keeps it), the final pair swapped.
        written = [c for c in d["runtime-result.json"]["checks"] if c["name"] == "r01: every still written"]
        d["runtime-result.json"]["checks"] = [c for c in d["runtime-result.json"]["checks"] if c not in written]
        last = ("r01-TR3-reload-up.png", "r01-TR3-reload-level.png", "r01-TR3-reload-game.png")
        d["runtime-result.json"]["stills"] = [s for s in d["runtime-result.json"]["stills"] if s["name"] not in last]
        up, level = (open(os.path.join(tmp, n), "rb").read() for n in last[:2])
        replace_still(tmp, last[0], level)
        replace_still(tmp, last[1], up)

    def game_stills_rgba(d, tmp):
        """Every game still re-encoded as RGBA with alpha 0 (its RGB samples kept)."""
        for f in os.listdir(tmp):
            if f.endswith("-game.png"):
                w, h, bpp, raw = _png_parts(os.path.join(tmp, f))
                rows = b"".join(b"\x00" + b"".join(bytes(line[i:i + 3]) + b"\x00" for i in range(0, len(line), 3)) for line in _rows(w, h, bpp, raw))

                def chunk(kind, data):
                    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)
                replace_still(tmp, f, b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                              + chunk(b"IDAT", zlib.compress(rows, 1)) + chunk(b"IEND", b""))
                break   # one still suffices: the format is refused per file

    def otp_outdoor_bounds_expanded(d, tmp):
        # The outdoor part's bounds grown over the upper floor in the survey file and runtime record (the manifest keeps
        # the original), and the upper floor's cells reassigned to it.
        rec = next(a for a in r01(d["runtime-result.json"])["surveyed"] if a["area"] == "OlegsTradingPost")

        def grow(parts):
            for l in parts:
                if l["part"] == "OlegsTradingPost":
                    l["boundsMin"] = [-200.0, -50.0, -200.0]
                    l["boundsMax"] = [200.0, 50.0, 200.0]
        grow(rec["localMapAreas"])

        def change(v):
            grow(v["localMapAreas"])
            for row in v["grid"]:
                if row[4] == "OTP_SecondFloor":
                    row[4] = "OlegsTradingPost"
        edit_json(tmp, "r01-survey-OlegsTradingPost.json", change)

    def spider_row_replayed(d, tmp):
        def change(v):
            outdoor = next(r for r in v["grid"] if r[4] == "SpiderCave")
            k = next(i for i, r in enumerate(v["grid"]) if r[4] == "SpiderCaveIndoor")
            v["grid"][k] = list(outdoor)
        edit_json(tmp, "r01-survey-SpiderCave.json", change)

    def drop_inventory(d, tmp):
        os.remove(os.path.join(tmp, "r01-inventory.json"))

    def tv3_clear_everywhere(d, _):
        # TV3 made clear through 12 m in both point copies, its first block and blocker cleared too (the timeline keeps 3 m).
        p = next(q for q in d["r01-points.json"] if q["id"] == "TV3")
        p["columnClearTo"], p["columnBlock"] = 12.0, None
        if "columnFirstBlocked" in p:
            p["columnFirstBlocked"] = None

    def no_points_manifest(d, tmp):
        os.remove(os.path.join(tmp, "r01-points-manifest.json"))
        d["r01-points-manifest.json"] = None
        reload_unit_box_down(d, tmp)

    def no_survey_manifest_bounds(d, tmp):
        os.remove(os.path.join(tmp, "r01-survey-manifest.json"))
        otp_outdoor_bounds_expanded(d, tmp)

    def still_with_trns(d, tmp):
        # A tRNS chunk keyed to SC1-up's colour inserted after IHDR; the harness's hash record updated to match.
        import hashlib
        name = "r01-SC1-up.png"
        b = open(os.path.join(tmp, name), "rb").read()
        trns = b"tRNS" + b"\x00\xff\x00\x00\x00\xff"
        chunk = struct.pack(">I", 6) + trns + struct.pack(">I", zlib.crc32(trns) & 0xFFFFFFFF)
        data = b[:33] + chunk + b[33:]
        replace_still(tmp, name, data)
        for s in d["runtime-result.json"]["stills"]:
            if s["name"] == name:
                s["sha256"], s["bytes"] = hashlib.sha256(data).hexdigest(), len(data)

    def written_check_deleted(d, _):
        d["runtime-result.json"]["checks"] = [c for c in d["runtime-result.json"]["checks"] if c["name"] != "r01: every still written"]

    def runtime_points_null(d, _):
        r01(d["runtime-result.json"])["points"] = None

    def timeline_still_count(d, tmp):
        path = os.path.join(tmp, "timeline.jsonl")
        with open(path, encoding="utf-8-sig") as f:
            events = [json.loads(x) for x in f if x.strip()]
        for e in events:
            if e.get("kind") == "check" and e.get("name") == "r01: every still written":
                e["data"]["expected"] = 98
        with open(path, "w", encoding="utf-8") as f:
            f.writelines(json.dumps(e) + "\n" for e in events)

    def drop_usable_record(d, _):
        d["runtime-result.json"]["checks"] = [c for c in d["runtime-result.json"]["checks"] if c["name"] != "r01: game-camera stills usable"]

    def boolean_heights(d, _):
        p = next(q for q in d["r01-points.json"] if q["id"] == "PA1")
        p["probeA"] = True
        p["offsets"][0]["probeB"] = False

    def empty_quad_render(d, _):
        next(q for q in d["r01-points.json"] if q["id"] == "CTRL-synthetic")["quadFacingUp"]["renderUp"] = {}

    def reencode(path):
        """The same pixels written as a different file: filter 0 on every row, another compression level."""
        w, h, bpp, raw = _png_parts(path)
        rows = b"".join(b"\x00" + bytes(line) for line in _rows(w, h, bpp, raw))

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)
        return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2 if bpp == 3 else 6, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(rows, 1)) + chunk(b"IEND", b""))

    def level_from_reencoded_up(d, tmp):
        for f in os.listdir(tmp):
            if f.endswith("-level.png"):
                replace_still(tmp, f, reencode(os.path.join(tmp, f[:-len("level.png")] + "up.png")))

    def relabel_otp_upper(d, tmp):
        # Oleg's upper floor's cells relabelled as the outdoor part (indoor class and counts otherwise consistent).
        def change(v):
            for row in v["grid"]:
                if row[4] == "OTP_SecondFloor":
                    row[4] = "OlegsTradingPost"
        edit_json(tmp, "r01-survey-OlegsTradingPost.json", change)

    def double_object(d, _):
        col = r01(d["runtime-result.json"])["reload"]["points"][0]["dormantColumn"]
        col["sceneSignature"].append(col["sceneSignature"][0])
        col["sceneInBandCount"] += 1   # consistent with itself: only the comparison with the first measurement can catch it

    def native_disagrees(d, _):
        for c in d["runtime-result.json"]["checks"]:
            if c["name"] == "r01: reload repeat reproduced":
                c["passed"] = False

    def drop_reload_signature(d, _):
        del r01(d["runtime-result.json"])["reload"]["points"][1]["dormantColumn"]["sceneSignature"]

    # ---- stills (a damaged still is a new file: the hard link to the run's own still is removed first)
    def replace_still(tmp, name, data):
        path = os.path.join(tmp, name)
        os.remove(path)
        with open(path, "wb") as h:
            h.write(data)

    def truncate_still(d, tmp):
        data = open(os.path.join(tmp, "r01-TV1-game.png"), "rb").read()
        replace_still(tmp, "r01-TV1-game.png", data[: len(data) // 2])

    def tiny_png(d, tmp):
        # A 20-byte file with a PNG signature and an IEND trailer, nothing else.
        replace_still(tmp, "r01-TV1-up.png", b"\x89PNG\r\n\x1a\n" + b"IEND\xaeB`\x82" + b"\x00" * 4)

    def bad_compression(d, tmp):
        # IHDR compression method set to 1 with a valid CRC: a well-formed chunk that no decoder accepts.
        data = bytearray(open(os.path.join(tmp, "r01-PA1-level.png"), "rb").read())
        data[26] = 1
        data[29:33] = struct.pack(">I", zlib.crc32(bytes(data[12:29])) & 0xFFFFFFFF)
        replace_still(tmp, "r01-PA1-level.png", bytes(data))

    STILL_RECORDS = ("r01: game-camera stills show the scene", "r01: game-camera stills usable")

    def still_record(d):
        found = [c for c in d["runtime-result.json"]["checks"] if c["name"] in STILL_RECORDS]
        assert len(found) == 1, "expected one game-still record"
        return found[0]

    def record_current_without_values(d, _):
        # A current-format record ("usable") with its per-still values removed.
        c = still_record(d)
        c["name"] = "r01: game-camera stills usable"
        c["data"]["measured"] = c["data"]["stills"]
        c["data"]["all"] = []

    def record_omits_os2(d, _):
        c = still_record(d)
        c["data"]["dark"] = [x for x in c["data"]["dark"] if "OS2" not in x]

    def frozen_level_stills(d, tmp):
        # Every level still replaced by the same frame (PA1's), nothing else changed.
        data = open(os.path.join(tmp, "r01-PA1-level.png"), "rb").read()
        for f in os.listdir(tmp):
            if f.endswith("-level.png") and f != "r01-PA1-level.png":
                replace_still(tmp, f, data)

    def level_from_up(d, tmp):
        # Each level still replaced by the same point's up still.
        for f in os.listdir(tmp):
            if f.endswith("-level.png"):
                replace_still(tmp, f, open(os.path.join(tmp, f[:-len("level.png")] + "up.png"), "rb").read())

    def record_incomplete(d, _):
        c = still_record(d)
        c["data"]["stills"] = 1
        c["data"]["dark"] = []
        if "measured" in c["data"]:
            c["data"]["measured"] = 1
            c["data"]["all"] = c["data"]["all"][:1]

    def all_game_dark(d, tmp):
        # Every game still replaced by the dark VT6 image; the run's own summary left as it was.
        data = open(os.path.join(tmp, "r01-VT6-game.png"), "rb").read()
        for f in os.listdir(tmp):
            if f.endswith("-game.png") and f != "r01-VT6-game.png":
                replace_still(tmp, f, data)

    def record_hides_dark(d, _):
        still_record(d)["data"]["dark"] = []

    def record_invents_dark(d, _):
        still_record(d)["data"]["dark"] += ["r01-PA1-game 0.0", "r01-TV1-game 0.0"]

    points("points: unmodified", lambda d, t: None, 0)
    points("points: PA1 and R-PA reduced to ids", strip({"PA1", "R-PA"}), 1)
    points("points: TV1 render-up absent", drop_render, 1)
    points("points: dormant controls replaced by a passed flag", fake_controls, 1)
    points("points: area records removed", no_areas, 1)
    points("points: reload transition failed", reload_failed, 1)
    points("points: repeat measurements removed", drop_repeat, 1)
    points("points: PA3 render-up height removed", drop_render_height, 1)
    points("points: reload TR1 render-up absent", drop_reload_render, 1)
    points("points: reload TR1 offsets and placements replaced by empty records", hollow_reload_offsets, 1)
    points("points: reload TR1 dormant column removed", drop_reload_dormant, 1)
    points("points: first TR1 dormant column removed", drop_first_dormant, 1)
    points("points: PA1 dormant column replaced by an empty record", hollow_dormant, 1)
    points("points: SL1 (the control point) reduced to its id", strip({"SL1"}), 1)
    points("points: PA1's lowest dormant entry without its height", inband_without_height, 1)
    points("points: PA1's lowest dormant entry with a null height", null_inband_height, 1)
    points("points: the synthetic control's removal record deleted", drop_control_removal, 1)
    points("points: each level still replaced by its point's up still", level_from_up, 1)
    points("points: every level still replaced by one frame", frozen_level_stills, 1)
    points("points: TR1 and its reload with emptied downward ray lists", empty_down_lists, 1)
    points("points: TR1 and its reload without downward ray lists", drop_down_lists, 1)
    points("points: reload TR1 render-down moved 10 m", shift_reload_render_down, 1)
    points("points: a game still truncated (corrupt PNG)", truncate_still, 1)
    points("points: an up still replaced by a 20-byte signature-and-trailer file", tiny_png, 1)
    points("points: every game still replaced by a dark image, summary kept", all_game_dark, 1)
    points("points: a level still with an invalid compression method (valid CRC)", bad_compression, 1)
    points("points: harness record says 1 still measured and none dark", record_incomplete, 1)
    points("points: harness record hides the dark stills", record_hides_dark, 1)
    points("points: harness record omits OS2 (0.236) from the dark list", record_omits_os2, 1)
    points("points: current-format harness record without per-still values", record_current_without_values, 1)
    points("points: harness record calls two lit stills dark", record_invents_dark, 1)
    points("points (full capture): unmodified", full(), 0)
    points("points (full capture): a reload scene object doubled", full(double_object), 1)
    points("points (full capture): harness reload verdict disagrees", full(native_disagrees), 1)
    points("points (full capture): reload scene signature absent", full(drop_reload_signature), 1)
    points("points (full capture): a reload dormant height moved 1,000 m, box and signature kept", full(raise_reload_height), 1)
    points("points (full capture): the stills-usable record deleted", full(drop_usable_record), 1)
    points("points: PA1 readings given as booleans", boolean_heights, 1)
    points("points: the synthetic quad's render-up record emptied", empty_quad_render, 1)
    points("points: each level still replaced by a lossless re-encoding of its up still", level_from_reencoded_up, 1)
    points("points (full capture): a unit-attached reload dormant height moved 1,000 m, box kept", full(raise_unit_height), 1)
    points("points: TV3 render-up given a height with no hit", render_height_without_hit, 1)
    points("points: the control box's render-up distance removed, its height kept", control_render_distance_dropped, 1)
    points("points: every up and level still swapped", swap_up_level, 1)
    points("points: the every-still-written record kept by name only", written_record_name_only, 1)
    points("points: TV4's render readings copied into TV3 in the points file", copy_tv4_render_to_tv3, 1, sync=False)
    points("points (full capture): a unit-attached reload entry moved 1,000 m with its box", full(move_unit_box_with_height), 1)
    points("points: TV1's up and level stills swapped, their hash entries removed", swap_tv1_unhashed, 1)
    points("points: the dormant-control record removed", drop_dormant_controls, 1)
    points("points (full capture): the harness's own stills verdict set to failed", full(stills_verdict_failed), 1)
    points("points: the runtime copy of the points deleted, TV4's render reading given to TV3", no_copy_tv4_to_tv3, 1, sync=False)
    points("points: TV3's capsule column made clear to 12 m, its first block kept", tv3_column_clear, 1)
    points("points: a reload unit box moved 0.5 m down in the runtime record only", reload_unit_box_down, 1, sync=False)
    points("points: the last shots' hashes and the still check removed, the final pair swapped", late_stills_forged, 1, sync=False)
    points("points: a game still re-encoded as RGBA", game_stills_rgba, 1)
    points("points: TV3 made clear to 12 m in both point copies with its block cleared (timeline keeps 3 m)", tv3_clear_everywhere, 1,
           sync=("points", "manifest", "checks"))
    points("points: the points manifest removed, a reload unit box moved", no_points_manifest, 1, sync=("points", "checks", "readings"))
    points("points: an up still given a tRNS transparency chunk, its hash record updated", still_with_trns, 1)
    points("points: only the still-written check deleted (numbers stay complete, stills refused)", written_check_deleted, 1,
           must="numerical evidence complete")
    points("points: the runtime copy of the points set to null (a refusal, not a crash)", runtime_points_null, 1, sync=("manifest", "checks", "readings"))
    points("points: the timeline's still-check count changed from 99 to 98", timeline_still_count, 1, sync=("points", "manifest"))
    survey("survey tables: unmodified", "survey_tables.py", lambda d, t: None, 0)
    survey("survey tables: one area dropped from record and files", "survey_tables.py", drop_area, 1)
    survey("dormant tables: unmodified", "dormant_tables.py", lambda d, t: None, 0)
    survey("dormant tables: one area dropped", "dormant_tables.py", drop_area, 1)
    survey("dormant tables: controls replaced by a passed flag", "dormant_tables.py", fail_controls, 1)
    survey("survey tables: area removed from inventory, record and files (manifest intact)", "survey_tables.py", drop_area_everywhere, 1,
           ("runtime-result.json", "r01-inventory.json"))
    survey("survey tables: grids emptied, counts kept", "survey_tables.py", empty_grids, 1)
    survey("dormant tables: grids emptied, counts kept", "dormant_tables.py", empty_grids, 1)
    survey("dormant tables: an object removed, its grid intersections kept", "dormant_tables.py", drop_dormant_object, 1)
    survey("dormant tables: dormant file names another area", "dormant_tables.py", wrong_area, 1)
    survey("dormant tables: dormant cell count changed", "dormant_tables.py", wrong_cells, 1)
    survey("dormant tables: a cell moved between objects (total kept)", "dormant_tables.py", inflate_object, 1)
    survey("dormant tables: light cubes made flat in worldY only", "dormant_tables.py", flatten_cubes, 1)
    survey("dormant tables: the palace part's indoor class removed from its survey file", "dormant_tables.py", drop_palace_class, 1)
    survey("survey tables: the palace part's indoor class removed from its survey file", "survey_tables.py", drop_palace_class, 1)
    survey("dormant tables: the palace main part's name cleared on its grid rows", "dormant_tables.py", clear_palace_part, 1)
    survey("survey tables: the palace main part's name cleared on its grid rows", "survey_tables.py", clear_palace_part, 1)
    survey("survey tables: Oleg's upper floor relabelled as the outdoor part", "survey_tables.py", relabel_otp_upper, 1)
    survey("dormant tables: Oleg's upper floor relabelled as the outdoor part", "dormant_tables.py", relabel_otp_upper, 1)
    survey("survey tables: Oleg's runtime parts removed, upper floor made outdoor in the file", "survey_tables.py", otp_parts_dropped_class_flipped, 1)
    survey("dormant tables: Oleg's runtime parts removed, upper floor made outdoor in the file", "dormant_tables.py", otp_parts_dropped_class_flipped, 1)
    survey("survey tables: x and navY swapped in Oleg's header, both floors relabelled outdoor", "survey_tables.py", header_swapped_otp_relabelled, 1)
    survey("survey tables: Oleg's upper floor made outdoor in the survey file and runtime record", "survey_tables.py", otp_class_flipped_both, 1)
    survey("dormant tables: Oleg's upper floor made outdoor in the survey file and runtime record", "dormant_tables.py", otp_class_flipped_both, 1)
    survey("survey tables: Oleg's outdoor bounds expanded in both records, upper floor reassigned", "survey_tables.py", otp_outdoor_bounds_expanded, 1)
    survey("dormant tables: Oleg's outdoor bounds expanded in both records, upper floor reassigned", "dormant_tables.py", otp_outdoor_bounds_expanded, 1)
    survey("survey tables: a SpiderCave outdoor row replayed over an indoor row", "survey_tables.py", spider_row_replayed, 1)
    survey("survey tables: the survey manifest removed, Oleg's outdoor bounds expanded in both records", "survey_tables.py", no_survey_manifest_bounds, 1)
    survey("dormant tables: the inventory removed (a refusal, not a crash)", "dormant_tables.py", drop_inventory, 1)
    survey("dormant tables: x and navY swapped in Oleg's header, both floors relabelled outdoor", "dormant_tables.py", header_swapped_otp_relabelled, 1)
    survey("survey tables (floor source recorded): unmodified", "survey_tables.py", with_floor_source(), 0)
    survey("survey tables (floor source recorded): count disagrees with the rows", "survey_tables.py", with_floor_source("count"), 1)
    survey("survey tables (floor source recorded): one row without it", "survey_tables.py", with_floor_source("row"), 1)
    survey("survey tables (floor source recorded): fallback claimed where floorY != navY", "survey_tables.py", with_floor_source("impossible"), 1)
    survey("dormant tables (floor source recorded): unmodified", "dormant_tables.py", with_floor_source(), 0)
    survey("dormant tables (floor source recorded): one row without it", "dormant_tables.py", with_floor_source("row"), 1)
    survey("dormant tables (floor source recorded): count disagrees with the rows", "dormant_tables.py", with_floor_source("count"), 1)
    survey("survey tables (floor source recorded): file and rows say none, runtime record keeps its count", "survey_tables.py", with_floor_source("record"), 1)
    survey("dormant tables (floor source recorded): file and rows say none, runtime record keeps its count", "dormant_tables.py", with_floor_source("record"), 1)
    shutil.rmtree(out_tmp, ignore_errors=True)
    shutil.rmtree(pixel_cache, ignore_errors=True)

    bad = [r for r in results if r[2] != r[1]]
    for name, expect, code, reason in results:
        print("%s %s (result %d, expected %d)%s" % ("PASS" if code == expect else "FAIL", name, code, expect, "\n      refused: %s" % reason if reason else ""))
    negatives = sum(1 for r in results if r[1] == 1)
    print("RESULT total=%d passed=%d failed=%d (%d damaged runs refused, %d unmodified baselines)" % (
        len(results), len(results) - len(bad), len(bad), negatives, len(results) - negatives))
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
