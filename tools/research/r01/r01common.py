"""Shared helpers for the KF-RESEARCH-01 offline analysis (standard library only).

Every script fails loudly (exit status 1, with the list of problems) instead of producing a partial result: a missing
area, point, label, control, repeat or file is an error, never a silently smaller table.
"""
import hashlib
import json
import math
import os
import re
import struct
import sys
import zlib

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


def timeline_checks(run):
    """The checks as the timeline logged them when they were made ((name, passed, data) in order), or None without a
    timeline. In all six runs these equal the runtime record's checks, data included."""
    path = os.path.join(run, "timeline.jsonl")
    if not os.path.exists(path):
        return None
    out = []
    with open(path, encoding="utf-8-sig") as f:
        for line in f:
            if line.strip():
                try:
                    e = json.loads(line)
                except ValueError:
                    return []
                if e.get("kind") == "check":
                    out.append((e.get("name"), e.get("passed"), e.get("data")))
    return out


def checks_differ(logged, recorded):
    """The names of the checks that differ between two (name, passed, data) lists."""
    return sorted({str(a[0]) for a in logged if a not in recorded} | {str(b[0]) for b in recorded if b not in logged}) or ["order"]


def timeline_events(run, kind):
    path = os.path.join(run, "timeline.jsonl")
    if not os.path.exists(path):
        return []
    with open(path, encoding="utf-8-sig") as f:
        return [e for e in (json.loads(x) for x in f if x.strip()) if e.get("kind") == kind]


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
    # The harness writes a manifest from its second revision on (the one that also writes dormant files): such a run
    # without one has lost a record the checks below compare with.
    if not os.path.exists(manifest_path) and any("dormantFile" in a for a in r01.get("surveyed") or []):
        problems.append("survey manifest missing from a run whose harness writes one")
    logged, recorded = timeline_checks(run), [(c.get("name"), c.get("passed"), c.get("data")) for c in result.get("checks", [])]
    if logged is None:
        problems.append("timeline.jsonl absent: the run's checks cannot be confirmed")
    elif logged != recorded:
        problems.append("the runtime record's checks differ from the timeline's: %s" % checks_differ(logged, recorded))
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


def floor_source(row, columns):
    """'mask', 'nav' (recorded fallback) or 'possible-nav' (legacy row with floorY == navY, which every fallback has).
    A grid whose columns declare floorSource must give it on every row, and a recorded fallback must have floorY == navY
    (the harness's fallback stores the navmesh height itself); anything else raises ValueError."""
    declared = "floorSource" in (columns or "").split(",")
    if declared:
        if len(row) < 17 or row[16] not in ("mask", "nav"):
            raise ValueError("row at %s, %s: floorSource missing or unknown (%r)" % (row[0], row[1], row[16] if len(row) >= 17 else None))
        if row[16] == "nav" and row[3] != row[2]:
            raise ValueError("row at %s, %s: recorded navmesh fallback with floorY %s != navY %s" % (row[0], row[1], row[3], row[2]))
        return row[16]
    if len(row) >= 17:
        raise ValueError("row at %s, %s: a floorSource value the columns do not declare" % (row[0], row[1]))
    return "possible-nav" if row[3] == row[2] else "mask"


def class_witnesses(run):
    """Two further records of each part's indoor class, written independently of the survey files: the inventory's
    blueprint parts (isIndoor by part name) and, in runs that write one, the survey manifest's per-area parts. In S, S'
    and S'' all 21 part entries agree with the survey files and runtime records."""
    inventory = None   # a missing inventory is reported by survey_areas; nothing to compare with here
    if os.path.exists(os.path.join(run, "r01-inventory.json")):
        inventory = {}
        for a in load_json(os.path.join(run, "r01-inventory.json")).get("areas") or []:
            for prt in a.get("parts") or []:
                inventory.setdefault(prt.get("name"), set()).add(prt.get("isIndoor"))
    path = os.path.join(run, "r01-survey-manifest.json")
    manifest = None
    if os.path.exists(path):
        manifest = {x.get("area"): {l.get("part"): (l.get("indoor"), l.get("boundsMin"), l.get("boundsMax")) for l in x.get("localMapAreas") or []}
                    for x in load_json(path).get("areas") or []}
    return inventory, manifest


def part_classes(area_record, grid_doc, witnesses=None):
    """Each local-map part's indoor class, as the survey file records it, checked against the runtime area record: the two
    lists must agree, every part a grid row names must be listed, and each class must be true or false. Raises ValueError
    (a dropped or altered class would silently move cells between the indoor and outdoor denominators)."""
    def classes(doc):
        out = {}
        for l in doc.get("localMapAreas") or []:
            if not isinstance(l, dict) or "part" not in l or not isinstance(l.get("indoor"), bool):
                raise ValueError("local-map part without a true/false indoor class: %s" % (l.get("part") if isinstance(l, dict) else l))
            out[l["part"]] = l["indoor"]
        return out
    grid_layout(area_record, grid_doc)
    # Every run (S, S', S'') records the parts in the runtime area record too; without it nothing can be cross-checked.
    if "localMapAreas" not in area_record:
        raise ValueError("runtime area record without its local-map parts")
    listed = classes(grid_doc)
    if classes(area_record) != listed:
        raise ValueError("indoor classes differ between the survey file and the runtime record")
    if _bounds(area_record) != _bounds(grid_doc):
        raise ValueError("local-map part bounds differ between the survey file and the runtime record")
    if witnesses is not None:
        inventory, manifest = witnesses
        wrong = [part for part, indoor in listed.items() if inventory is not None and inventory.get(part) != {indoor}]
        # The manifest also records each part's bounds (equal to the runtime record's in S' and S'').
        mine = {l["part"]: (l["indoor"], l.get("boundsMin"), l.get("boundsMax")) for l in grid_doc.get("localMapAreas") or []}
        if manifest is not None and manifest.get(grid_doc.get("area")) != mine:
            wrong.append("manifest")
        if wrong:
            raise ValueError("indoor classes or bounds disagree with the inventory or survey manifest: %s" % wrong)
    unlisted = sorted({str(r[4]) for r in grid_doc.get("grid") or [] if r[4] is not None and r[4] not in listed})
    if unlisted:
        raise ValueError("grid parts with no listed class: %s" % unlisted)
    # The harness takes each cell's part from the nearest local-map area, so a cell without one is possible only in an
    # area that lists none (none in S or S').
    if listed and any(r[4] is None for r in grid_doc.get("grid") or []):
        raise ValueError("%d grid cells without a part although the area lists %d" % (sum(1 for r in grid_doc["grid"] if r[4] is None), len(listed)))
    # The nearest local-map area is the one whose horizontal bounds are nearest the cell (inside: distance 0). That rule
    # reproduces every label of S, S' and S'' (15,370 cells inside exactly one part's bounds, 128 outside all, no overlap),
    # so a label that names another part is a relabelled cell, which would move it between denominators.
    if len(listed) > 1:
        bounds = _bounds(grid_doc)
        ix, iz = 0, 1
        wrong = []
        for r in grid_doc.get("grid") or []:
            x, z = r[ix], r[iz]
            if not _num(x) or not _num(z):
                raise ValueError("grid cell without numeric coordinates: %s" % r[:2])
            gaps = {part: math.hypot(max(lo[0] - x, 0, x - hi[0]), max(lo[2] - z, 0, z - hi[2])) for part, (lo, hi) in bounds.items()}
            best = min(gaps.values())
            if gaps.get(r[4], float("inf")) - best > PART_TIE:
                wrong.append((x, z, r[4], min(gaps, key=gaps.get)))
        if wrong:
            raise ValueError("%d grid cells labelled with a part other than the nearest local-map bounds, e.g. %s" % (len(wrong), wrong[:2]))
    return listed


PART_TIE = 0.01  # metres: parts this close to equally near are both accepted


def _num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def _bounds(doc):
    """Each part's horizontal bounds (boundsMin, boundsMax as three numbers each)."""
    out = {}
    for l in doc.get("localMapAreas") or []:
        lo, hi = l.get("boundsMin"), l.get("boundsMax")
        if not (isinstance(lo, list) and isinstance(hi, list) and len(lo) == 3 and len(hi) == 3 and all(_num(v) for v in lo + hi)):
            raise ValueError("local-map part %s without numeric bounds" % l.get("part"))
        out[l["part"]] = (tuple(lo), tuple(hi))
    return out


# The survey grid's columns, in the harness's order. The scripts read rows by position, so a file must use one of the
# three layouts the harness has written (S: 14 columns, S': 16 with the dormant columns, S'': 17 with floorSource), and
# its header must be the runtime record's.
GRID_COLUMNS = ("x,z,navY,floorY,part,probeA,probeB,probeBName,downFirstAboveY,downFirstName,insideCount,columnClearTo,"
                "columnBlockName,stackedUpFacing,dormantInBand,dormantLowestName,floorSource").split(",")


def grid_layout(area_record, grid_doc):
    """Raise ValueError unless the grid header is a known layout and equals the runtime area record's."""
    cols = grid_doc.get("gridColumns")
    if not isinstance(cols, str) or cols.split(",") not in (GRID_COLUMNS[:14], GRID_COLUMNS[:16], GRID_COLUMNS):
        raise ValueError("unknown grid column layout: %s" % cols)
    if area_record.get("gridColumns") != cols:
        raise ValueError("grid column header differs between the survey file and the runtime record")
    if any(not isinstance(r, list) or len(r) != len(cols.split(",")) for r in grid_doc.get("grid") or []):
        raise ValueError("grid rows that do not match the %d-column header" % len(cols.split(",")))
    # One row per sampled bin: no two rows of an area share a node position (x, z and navmesh height; stacked samples
    # differ in height). True of every area of S, S' and S''.
    seen = [(r[0], r[1], r[2]) for r in grid_doc.get("grid") or []]
    if len(set(seen)) != len(seen):
        raise ValueError("%d grid rows repeat another row's position" % (len(seen) - len(set(seen))))


def grid_floor_sources(area_record, grid_doc):
    """Every row's floor source (floor_source), with the navmesh-fallback count checked three ways when the run records it:
    the rows, the survey file's floorFromNavmesh and the runtime area record's must agree. Raises ValueError."""
    grid_layout(area_record, grid_doc)
    columns = grid_doc.get("gridColumns")
    sources = [floor_source(r, columns) for r in grid_doc.get("grid") or []]
    if "floorSource" in (columns or "").split(","):
        counts = (sources.count("nav"), grid_doc.get("floorFromNavmesh"), area_record.get("floorFromNavmesh"))
        if len(set(counts)) != 1:
            raise ValueError("navmesh-fallback rows %d, survey file says %s, runtime record says %s" % counts)
    elif "floorFromNavmesh" in grid_doc or "floorFromNavmesh" in area_record:
        raise ValueError("a navmesh-fallback count without the floorSource column")
    return sources


PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


def _png_parts(path):
    """Parse a PNG strictly: signature, every chunk's length and CRC, IHDR first (8-bit RGB or RGBA, not interlaced, at
    least 64 x 64), IEND last with nothing after it, and IDAT data that inflates to exactly one filter byte (0-4) plus one
    row per scanline. Returns (width, height, bytes per pixel, inflated data); raises ValueError otherwise."""
    with open(path, "rb") as f:
        b = f.read()
    if b[:8] != PNG_SIGNATURE:
        raise ValueError("no PNG signature")
    i, ihdr, idat, ended = 8, None, [], False
    while i < len(b):
        if i + 12 > len(b):
            raise ValueError("truncated chunk header")
        n = struct.unpack(">I", b[i:i + 4])[0]
        kind, data = b[i + 4:i + 8], b[i + 8:i + 8 + n]
        if len(data) != n or i + 12 + n > len(b):
            raise ValueError("truncated %s chunk" % kind)
        if struct.unpack(">I", b[i + 8 + n:i + 12 + n])[0] != zlib.crc32(kind + data) & 0xFFFFFFFF:
            raise ValueError("CRC mismatch in %s" % kind)
        if ihdr is None and kind != b"IHDR":
            raise ValueError("first chunk is not IHDR")
        if kind not in (b"IHDR", b"IDAT", b"IEND"):
            # Unity's stills hold nothing else (every still of the six runs); an ancillary chunk such as tRNS could
            # change how the image displays without changing its pixels.
            raise ValueError("unexpected %s chunk" % kind)
        if kind == b"IHDR":
            if n != 13 or ihdr is not None:
                raise ValueError("bad or repeated IHDR")
            ihdr = struct.unpack(">IIBBBBB", data)
        elif kind == b"IDAT":
            idat.append(data)
        elif kind == b"IEND":
            ended = True
            i += 12 + n
            break
        i += 12 + n
    if not ended or i != len(b):
        raise ValueError("no IEND, or data after it")
    w, h, depth, colour, compression, filtering, interlace = ihdr
    # Unity writes the stills as 8-bit RGB (every still of P, P' and P''); an alpha channel is not the harness's output.
    if depth != 8 or colour != 2 or compression != 0 or filtering != 0 or interlace != 0 or w < 64 or h < 64:
        raise ValueError("unexpected format %s" % (ihdr,))
    bpp = 3 if colour == 2 else 4
    try:
        raw = zlib.decompress(b"".join(idat))
    except zlib.error as e:
        raise ValueError("image data does not inflate: %s" % e)
    if len(raw) != h * (w * bpp + 1) or any(raw[r * (w * bpp + 1)] > 4 for r in range(h)):
        raise ValueError("image data size or row filters invalid")
    return w, h, bpp, raw


def still_problem(path):
    """None for a structurally complete PNG (see _png_parts); otherwise why it is unusable as evidence."""
    if not os.path.exists(path) or os.path.getsize(path) == 0:
        return "missing or empty"
    try:
        _png_parts(path)
    except ValueError as e:
        return "corrupt PNG (%s)" % e
    return None


def _rows(w, h, bpp, raw):
    """Unfilter the scanlines (PNG filters None, Sub, Up, Average, Paeth), top row first."""
    stride = w * bpp
    prev = bytearray(stride)
    for r in range(h):
        f = raw[r * (stride + 1)]
        line = bytearray(raw[r * (stride + 1) + 1:(r + 1) * (stride + 1)])
        if f == 1:
            for x in range(bpp, stride):
                line[x] = (line[x] + line[x - bpp]) & 255
        elif f == 2:
            line = bytearray((a + c) & 255 for a, c in zip(line, prev))
        elif f == 3:
            for x in range(stride):
                line[x] = (line[x] + ((line[x - bpp] if x >= bpp else 0) + prev[x]) // 2) & 255
        elif f == 4:
            for x in range(stride):
                a = line[x - bpp] if x >= bpp else 0
                c = prev[x - bpp] if x >= bpp else 0
                up = prev[x]
                pv = a + up - c
                pa, pb, pc = abs(pv - a), abs(pv - up), abs(pv - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else up if pb <= pc else c)) & 255
        yield line
        prev = line


def decoded(path):
    """One full decode of a still: (pixel digest, visible fraction). The digest is the SHA-256 of the image size and its
    unfiltered RGB samples (alpha dropped), so a lossless re-encoding of one frame as another file is still recognised as
    the same frame. The visible fraction is the harness's own darkness metric (CeilingResearch.VisibleFraction),
    recomputed from the pixels: of 32 x 18 samples over the central 60% of the frame, the fraction whose brightest
    channel exceeds 0.03 (8 of 255). Unity's texture rows run bottom-up; the sample rows are symmetric about the centre,
    so the set differs by at most one row.

    With R01_PIXEL_CACHE set to a folder, results are cached there under the SHA-256 of the file's exact bytes (the
    self-test reuses one run's stills across many cases); without it nothing is cached."""
    with open(path, "rb") as f:
        key = hashlib.sha256(f.read()).hexdigest()
    cache = os.environ.get("R01_PIXEL_CACHE")
    if cache:
        hit = os.path.join(cache, key + ".json")
        if os.path.exists(hit):
            with open(hit, encoding="utf-8") as f:
                v = json.load(f)
            return v["digest"], v["visible"]
    w, h, bpp, raw = _png_parts(path)
    ys = {int(h * (0.2 + 0.6 * (gy + 0.5) / 18)): gy for gy in range(18)}
    xs = [int(w * (0.2 + 0.6 * (gx + 0.5) / 32)) for gx in range(32)]
    seen = total = 0
    digest = hashlib.sha256(struct.pack(">II", w, h))
    for y, line in enumerate(_rows(w, h, bpp, raw)):
        if (h - 1 - y) in ys:   # the harness's y counts from the bottom
            for x in xs:
                total += 1
                if max(line[x * bpp:x * bpp + 3]) > 0.03 * 255:
                    seen += 1
        if bpp == 4:
            line = bytearray(line)
            del line[3::4]
        digest.update(line)
    result = (digest.hexdigest(), seen / total if total else 0.0)
    if cache:
        os.makedirs(cache, exist_ok=True)
        with open(os.path.join(cache, key + ".json"), "w", encoding="utf-8") as f:
            json.dump({"digest": result[0], "visible": result[1]}, f)
    return result


def visible_fraction(path):
    """The harness's darkness metric recomputed from the file's pixels (see decoded)."""
    return decoded(path)[1]
