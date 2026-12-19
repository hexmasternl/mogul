"""Builds, reports, reviews and exports the fixed-grip chair lift kit at the detail level
(game-art-detail-chair-lifts 3.1-4.2).

Headless (regenerates chair_lifts.blend, report.txt and the FBX files in Content/Models/Lifts/Chair):
    blender -b --factory-startup --python art/blender/lifts/chair/build_chair.py
        [-- --no-bake --no-export --no-save --review]

Parts are empties ChairLift_{Type}_{Part} (or ChairLift_Tower_{Part} for the shared tower pieces) with children
..._LOD0 and ..._LOD1, finished through the foundation (palette UV, Detail UV in metres, baked AO, MogulDetail_*
materials, canopy, machine house, counterweight and hut roofs on MogulDetailRoof). Stations also carry
..._SnowCap_LOD0/1 (Heavy snow: roof caps with their lip, rolls on railings, maze and sign, icicles) and
..._Sign_LOD0/1 (the lift sign's number quads, which the game re-points at the lift's number). Chairs carry
SitPoint_1..n empties. The mast segment and the ladder are unit pieces placed by the game, so they are not baked.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.dirname(HERE), os.path.dirname(os.path.dirname(HERE)),
          os.path.join(os.path.dirname(os.path.dirname(HERE)), "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import chair_kit as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import lift_station_kit as lsk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "ChairLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Chair")
BLEND = os.path.join(HERE, "chair_lifts.blend")

STATIONS = ("BaseStation", "TopStation")
TYPE_PARTS = ("BaseStation", "TopStation", "Bullwheel", "TowerHead_Support", "TowerHead_Compression", "Chair_BarUp",
              "Chair_BarDown")
SHARED_PARTS = ("Tower_Foundation", "Tower_MastSegment", "Tower_Ladder")
NO_BAKE = ("Tower_MastSegment", "Tower_Ladder")
IN_AIR = ("Bullwheel", "TowerHead_Support", "TowerHead_Compression", "Chair_BarUp", "Chair_BarDown", "Tower_Ladder")

# look-and-feel §5 (mb.BUDGETS chair-*): station incl. its bullwheel and snow 12,000, 20 m tower 1,400, chairs by seats.
STATION_CAP = mb.lod_budget("chair-station", 0)
TOWER_CAP = mb.lod_budget("chair-tower", 0)
CHAIR_CAP = {"Double": 450, "Triple": 520, "Quad": 600}
LINE_CAP = 180000
QUAD_LINE = {"towers": 15, "chairs": 171, "cable": 564}     # the 2,000 m Quad of the sandbox (2,142 m)


def name_of(kind, part, lod=None):
    base = f"ChairLift_{part}" if kind is None else f"ChairLift_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def _part(kind, part, lod):
    """(body bmesh, sign bmesh or None)."""
    if kind is None:
        return {"Tower_Foundation": k.tower_foundation, "Tower_MastSegment": k.tower_mast_segment,
                "Tower_Ladder": k.tower_ladder}[part](lod), None
    spec = k.TYPES[kind]
    g = spec["gauge"]
    if part == "BaseStation":
        return k.base_station(g, lod)
    if part == "TopStation":
        return k.top_station(g, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, lod), None
    if part.startswith("TowerHead"):
        return k.tower_head(g, part.endswith("Compression"), lod), None
    return k.chair(spec["width"], spec["seats"], part.endswith("BarDown"), lod), None


def _layout(kind, part):
    """Review layout: one row per type 40 m apart, parts side by side; the bullwheel sits in the base station."""
    if kind is None:
        return Vector((-14.0 + 3.0 * SHARED_PARTS.index(part), 0.0, 0.0))
    row = list(k.TYPES).index(kind)
    x = {"BaseStation": 0, "Bullwheel": 0, "TopStation": 26, "TowerHead_Support": 44, "TowerHead_Compression": 52,
         "Chair_BarUp": 60, "Chair_BarDown": 64}[part]
    z = {"TowerHead_Support": 8.0, "TowerHead_Compression": 8.0, "Chair_BarUp": 3.5, "Chair_BarDown": 3.5}.get(part, 0.0)
    return Vector((x, -40.0 * row, z))


def triangulate(bm):
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")


def roof_first(obj):
    mesh = obj.data
    names = [m.name if m else "" for m in mesh.materials]
    if mb.DETAIL_ROOF_MATERIAL not in names or names.index(mb.DETAIL_ROOF_MATERIAL) == 0:
        return
    i = names.index(mb.DETAIL_ROOF_MATERIAL)
    order = [i] + [j for j in range(len(names)) if j != i]
    remap = {old: new for new, old in enumerate(order)}
    mats = [mesh.materials[j] for j in order]
    indices = [remap[p.material_index] for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, idx in zip(mesh.polygons, indices):
        p.material_index = idx


def finish_object(bm, name, root, col, bake, ground, split):
    triangulate(bm)
    bad = len(dk.untagged_faces(bm))
    if bad:
        print(f"[chair] {name}: {bad} untagged faces")
    obj = dk.to_object(bm, name, root, col)
    mb.finish(obj)
    lsk.apply_glyphs(obj)
    cap = mb.split_snow(obj) if split else None
    roof_first(obj)
    if bake:
        mb.bake_ao(obj, cap, ground=ground, samples=32)
    return obj, cap


def parts():
    return [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]


def build_all(bake=True):
    """Every part, LOD0 and LOD1, laid out for review in the ChairLifts collection."""
    col = _collection(COLLECTION)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for kind, part in parts():
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = _layout(kind, part)
        for lod in (0, 1):
            body, sign = _part(kind, part, lod)
            finish_object(body, name_of(kind, part, lod), root, col, bake and part not in NO_BAKE,
                          ground=part not in IN_AIR, split=part in STATIONS)
            if sign is not None and len(sign.faces):
                finish_object(sign, f"{name_of(kind, part)}_Sign_LOD{lod}", root, col, False, False, False)
            elif sign is not None:
                sign.free()
        if part.startswith("Chair_"):
            spec = k.TYPES[kind]
            for i, p in enumerate(k.sitting_points(spec["width"], spec["seats"])):
                e = bpy.data.objects.new(f"{name_of(kind, part)}_SitPoint_{i + 1}", None)
                col.objects.link(e)
                e.parent = root
                e.location = p
                e.empty_display_size = 0.15
    show(0)
    return [o.name for o in col.objects if o.type == "EMPTY" and o.parent is None]


def show(lod, heavy=False):
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH" and "_LOD" in o.name:
            hidden = mb.lod_of(o.name) != lod or (not heavy and "_SnowCap_" in o.name)
            o.hide_set(hidden)
            o.hide_render = hidden


# --- report -----------------------------------------------------------------------------------------------------


def _objs(kind, part, lod):
    root = bpy.data.objects[name_of(kind, part)]
    return [o for o in root.children if o.type == "MESH" and mb.lod_of(o.name) == lod]


def _tris(kind, part, lod):
    return sum(mb.triangles(o) for o in _objs(kind, part, lod))


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def tower_tris(kind, height, lod=0, head="TowerHead_Support"):
    n = height - k.HEAD_OFFSET
    ladder = _tris(None, "Tower_Ladder", lod) if lod == 0 else 0     # the view places ladders on LOD0 only
    return _tris(None, "Tower_Foundation", lod) + n * (_tris(None, "Tower_MastSegment", lod) + ladder) + _tris(kind, head, lod)


def _swatch_verts(obj, swatch):
    u, v = mb.swatch_uv(swatch)
    uv = obj.data.uv_layers[0].data
    out = []
    for poly in obj.data.polygons:
        l0 = poly.loop_indices[0]
        if abs(uv[l0].uv[0] - u) < 1e-4 and abs(uv[l0].uv[1] - v) < 1e-4:
            out.extend(Vector(obj.data.vertices[i].co) for i in poly.vertices)
    return out


def measurements(kind):
    spec = k.TYPES[kind]
    wheel = _mesh(kind, "Bullwheel", 0)
    radii = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices]
    groove = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices if abs(v.co.z - k.CABLE_HEIGHT) < 1e-4
              and math.hypot(v.co.x, v.co.y) > spec["gauge"] / 2 - 0.1]
    head = _mesh(kind, "TowerHead_Support", 0)
    sheaves = [v.co for v in head.data.vertices if abs(abs(v.co.x) - spec["gauge"] / 2) < 0.08 and abs(v.co.y) < 0.99
               and abs(v.co.z) < 0.41]
    chair = _mesh(kind, "Chair_BarUp", 0)
    seat = [v.co for v in chair.data.vertices if abs(v.co.z + k.GRIP_TO_SEAT) < 1e-4 and v.co.y > -0.27]
    seat_width = max(p.x for p in seat) - min(p.x for p in seat)
    seat_top = max(v.co.z for v in chair.data.vertices if v.co.y > -0.27 and v.co.z < -2.0 and abs(v.co.x) < spec["width"] / 2)
    base = _mesh(kind, "BaseStation", 0)
    r = spec["gauge"] / 2
    floor = max(v.co.z for v in base.data.vertices if abs(v.co.x - r) < 1.3 and abs(v.co.y - k.LOAD_LINE) < 0.5
                and v.co.z < 0.3)
    top = _mesh(kind, "TopStation", 0)
    edge = max(v.co.z for v in top.data.vertices if abs(v.co.x - r) < 1.0 and abs(v.co.y + k.UNLOAD_BEFORE) < 0.08
               and v.co.z < 0.5)
    return {
        "bullwheel groove diameter": round(2 * min(groove), 3) if groove else None,
        "bullwheel rim diameter": round(2 * max(radii), 3),
        "sheaves at x = +-": round(sum(abs(p.x) for p in sheaves) / max(1, len(sheaves)), 3),
        "seat width": round(seat_width, 3),
        "seat above the loading area": round(k.CABLE_HEIGHT + seat_top - floor, 3),
        "seat above the unloading edge": round(k.CABLE_HEIGHT + seat_top - edge, 3),
        "grip to seat": round(-seat_top, 3),
        "passing gap": round(spec["gauge"] - seat_width, 3),
        "sitting points": len([o for o in bpy.data.objects[name_of(kind, "Chair_BarUp")].children if "SitPoint" in o.name]),
    }


def materials():
    names = set()
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH":
            names |= {m.name for m in o.data.materials if m}
    return sorted(names)


def report():
    lines = ["Chair lift kit report (game-art-detail-chair-lifts 3.9)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  OVER ") + text)

    for part in SHARED_PARTS:
        lines.append(f"  --   {part}: LOD0 {_tris(None, part, 0)}, LOD1 {_tris(None, part, 1)}")
    seat_ranges = {"Double": (1.1, 1.3), "Triple": (1.6, 1.9), "Quad": (2.1, 2.5)}
    for kind, spec in k.TYPES.items():
        lines.append(f"{kind} (gauge {spec['gauge']} m, {spec['seats']} seats)")
        m = measurements(kind)
        for key, value in m.items():
            lines.append(f"       {key:34s} {value}")
        check(abs(m["bullwheel groove diameter"] - spec["gauge"]) <= 0.01, "bullwheel groove = gauge")
        check(abs(m["bullwheel rim diameter"] - spec["gauge"] - 0.1) <= 0.01, "rim 5 cm beyond the groove")
        check(abs(m["sheaves at x = +-"] - spec["gauge"] / 2) <= 0.01, "head sheaves at +-gauge/2")
        lo, hi = seat_ranges[kind]
        check(lo <= m["seat width"] <= hi, f"seat width in {lo}-{hi}")
        check(0.45 <= m["seat above the loading area"] <= 0.55, "seat 0.45-0.55 m above the loading area")
        check(0.45 <= m["seat above the unloading edge"] <= 0.55, "seat 0.45-0.55 m above the unloading edge")
        check(abs(m["grip to seat"] - k.GRIP_TO_SEAT) < 1e-3, "grip to seat 2.7 m")
        check(m["passing gap"] >= 1.5, "passing chairs >= 1.5 m apart")
        check(m["sitting points"] == spec["seats"], "one sitting point per place")
        wheel0, wheel1 = _tris(kind, "Bullwheel", 0), _tris(kind, "Bullwheel", 1)
        for part in TYPE_PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            if part in STATIONS:
                check(t0 + wheel0 <= STATION_CAP, f"{part}: LOD0 {t0} + wheel {wheel0} = {t0 + wheel0} <= {STATION_CAP}"
                      " (incl. snow and sign)")
                check(t1 + wheel1 <= 0.3 * (t0 + wheel0), f"{part}: LOD1 {t1 + wheel1} ({(t1 + wheel1) / (t0 + wheel0):.0%})")
            elif part.startswith("Chair"):
                check(t0 <= CHAIR_CAP[kind], f"{part}: LOD0 {t0} <= {CHAIR_CAP[kind]}")
                check(t1 <= 0.3 * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%})")
            elif part != "Bullwheel":
                check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
        for head in ("TowerHead_Support", "TowerHead_Compression"):
            t20, t20l = tower_tris(kind, 20, 0, head), tower_tris(kind, 20, 1, head)
            check(t20 <= TOWER_CAP and t20l <= 0.3 * t20, f"20 m tower ({head[10:]}) {t20} <= {TOWER_CAP}, LOD1 {t20l} "
                  f"({t20l / t20:.0%})")
    q = "Quad"
    st = _tris(q, "BaseStation", 0) + _tris(q, "TopStation", 0) + 2 * _tris(q, "Bullwheel", 0)
    chair = max(_tris(q, "Chair_BarUp", 0), _tris(q, "Chair_BarDown", 0))
    total = st + QUAD_LINE["towers"] * tower_tris(q, 20) + QUAD_LINE["chairs"] * chair + QUAD_LINE["cable"]
    check(total <= LINE_CAP, f"2,000 m Quad at full detail (every tower 20 m, every chair LOD0): {st} + "
          f"{QUAD_LINE['towers']} x {tower_tris(q, 20)} + {QUAD_LINE['chairs']} x {chair} + {QUAD_LINE['cable']} = "
          f"{total} <= {LINE_CAP}")
    mats = materials()
    check(all(n.startswith("MogulDetail") for n in mats), f"materials {', '.join(mats)}")
    lit = sum(1 for o in bpy.data.collections[COLLECTION].all_objects if o.type == "MESH"
              and o.data.attributes.get(dk.NIGHT_KIND_LAYER) is not None
              and any(a.value for a in o.data.attributes[dk.NIGHT_KIND_LAYER].data))
    check(lit == 0, f"{lit} objects tagged for night lights (stations stay dark)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME CHECKS FAILED")
    return "\n".join(lines)


# --- review -----------------------------------------------------------------------------------------------------


def _copy(src, parent, col, name, location, scale=(1, 1, 1)):
    ob = bpy.data.objects.new(name, src.data)
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    ob.scale = scale
    return ob


def line_review_root(kind):
    """Towers of 6 m and 20 m with the support head and a 12 m compression tower, assembled as the game does
    (segment k scaled by taper^k, ladders unscaled at the mast face), and both chairs, for the review set."""
    col = _collection(COLLECTION)
    root = bpy.data.objects.new(f"ChairLift_{kind}_Line", None)
    col.objects.link(root)
    root.location = (120.0, -40.0 * list(k.TYPES).index(kind), 0.0)
    made = []
    for lod in (0, 1):
        for i, (height, head) in enumerate(((6, "Support"), (20, "Support"), (12, "Compression"))):
            x = i * 8.0
            made.append(_copy(_mesh(None, "Tower_Foundation", lod), root, col, f"LR_{kind}_{i}_F_LOD{lod}", (x, 0, 0)))
            for s in range(height - k.HEAD_OFFSET):
                t = k.MAST_TAPER ** s
                made.append(_copy(_mesh(None, "Tower_MastSegment", lod), root, col, f"LR_{kind}_{i}_S{s}_LOD{lod}",
                                  (x, 0, s), (t, t, 1)))
                if lod == 0:
                    made.append(_copy(_mesh(None, "Tower_Ladder", 0), root, col, f"LR_{kind}_{i}_L{s}_LOD0",
                                      (x, -k.MAST_FACE * t, s)))
            made.append(_copy(_mesh(kind, f"TowerHead_{head}", lod), root, col, f"LR_{kind}_{i}_H_LOD{lod}", (x, 0, height)))
        for j, part in enumerate(("Chair_BarUp", "Chair_BarDown")):
            made.append(_copy(_mesh(kind, part, lod), root, col, f"LR_{kind}_{part}_LOD{lod}", (24.0 + 3.5 * j, 0, 4.0)))
    bpy.context.view_layer.update()
    return root, made


def review_all(kinds=None):
    import review_kit
    area = os.path.join("lifts", "chair")
    out = {}
    for kind in kinds or k.TYPES:
        for station in STATIONS:
            root = bpy.data.objects[name_of(kind, station)]
            wheel = bpy.data.objects[name_of(kind, "Bullwheel")]
            saved = (wheel.parent, wheel.location.copy())
            wheel.parent = root
            wheel.location = (0.0, 0.0, 0.0)
            bpy.context.view_layer.update()   # the review frames on world bounds
            try:
                res = review_kit.review(root, "chair-station", area=area, model=name_of(kind, station), glow=False)
            finally:
                wheel.parent, wheel.location = saved
            out[name_of(kind, station)] = res.get("triangles", "")
        root, made = line_review_root(kind)
        try:
            review_kit.review(root, "chair-tower", area=area, model=f"ChairLift_{kind}_Line", night=False, report=False,
                              glow=False)
        finally:
            for o in made:
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.objects.remove(root, do_unlink=True)
    return out


# --- export -----------------------------------------------------------------------------------------------------


def export_all():
    """One FBX per part into Content/Models/Lifts/Chair (root moved to the origin; detail slots merged)."""
    import build_apartments as ba
    col = bpy.data.collections[COLLECTION]
    for o in col.all_objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, part in parts():
        root = bpy.data.objects[name_of(kind, part)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        kids = [c for c in root.children_recursive if c.type == "MESH"]
        slots = [ba.merge_detail_slots(m) for m in kids]
        try:
            paths.append(mb.export_fbx(root.name, EXPORT_FOLDER))
        finally:
            for m, s in zip(kids, slots):
                ba.restore_slots(m, s)
            root.location = saved
    show(0)
    return paths


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a)
    rep = report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        kinds = [x for x in a if x in k.TYPES]
        print("REVIEW", review_all(kinds or None))
    if "--no-export" not in a:
        print("EXPORT", len(export_all()))
    if "--no-save" not in a:
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
