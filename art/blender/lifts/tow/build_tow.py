"""Builds, reports, reviews and exports the tow lift kits at the detail level (game-art-detail-tow-lifts 3.1-3.9).

Headless (regenerates tow_lifts.blend, report.txt and the 22 FBX files in Content/Models/Lifts/Tow):
    blender -b --factory-startup --python art/blender/lifts/tow/build_tow.py
        [-- --no-bake --no-export --no-save --review --sheet]

Every part is an empty TowLift_{Type}_{Part} with children TowLift_{Type}_{Part}_LOD0 and _LOD1, finished through
the foundation (palette UV, Detail UV in metres, baked AO, MogulDetail_* materials, the hut roof on MogulDetailRoof).
Stations also carry TowLift_{Type}_{Station}_SnowCap_LOD0/1 (Heavy snow: roof cap with its lip, rolls on rails, maze
and sign, icicles) and the base station TowLift_{Type}_BaseStation_Sign_LOD0 (the sign's number quads, which the
game copies once per lift and points at the lift's number). Pole heads carry their plate's digit quads; the mast's
-Y faces carry the `ladder` kind.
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

import detail_kit as dk  # noqa: E402
import lift_station_kit as lsk  # noqa: E402
import mogul_blender as mb  # noqa: E402
import tow_kit as k  # noqa: E402

COLLECTION = "TowLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Tow")
BLEND = os.path.join(HERE, "tow_lifts.blend")

STATIONS = ("BaseStation", "TopStation")
WHEEL = ("Bullwheel",)
POLE = ("PoleFoundation", "PoleMast", "PoleHead")
CARRIER_PIECES = ("CarrierHead", "CarrierRod", "CarrierEnd")
CARRIERS = ("CarrierEmpty", "CarrierRidden")
PARTS = STATIONS + WHEEL + POLE + CARRIER_PIECES + CARRIERS

# Spec caps (look-and-feel §5, mb.BUDGETS tow-*) and the design D8 authoring targets.
BUDGET = {"station": mb.lod_budget("tow-station", 0), "pole": mb.lod_budget("tow-pole", 0),
          "carrier": mb.lod_budget("tow-carrier", 0)}
TARGET = {"station": 7600, "pole": 850, "carrier": 190}
NO_BAKE = ("PoleMast", "CarrierRod")          # unit pieces scaled at runtime: a baked gradient would stretch
IN_AIR = ("PoleHead",) + CARRIER_PIECES + CARRIERS + WHEEL


def name_of(kind, part, lod=None):
    return f"TowLift_{kind}_{part}" + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def _part(kind, part, lod):
    """(body bmesh, sign bmesh or None)."""
    spec = k.TYPES[kind]
    g, c = spec["gauge"], spec["colour"]
    if part == "BaseStation":
        return k.base_station(g, c, lod)
    if part == "TopStation":
        return k.top_station(g, c, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, c, lod), None
    if part == "PoleFoundation":
        return k.pole_foundation(lod), None
    if part == "PoleMast":
        return k.pole_mast(c, lod), None
    if part == "PoleHead":
        return k.pole_head(g, c, lod), None
    if part == "CarrierHead":
        return k.carrier_head(kind, c, lod), None
    if part == "CarrierRod":
        return k.carrier_rod(kind, lod), None
    if part == "CarrierEnd":
        return k.carrier_end(kind, c, lod), None
    return k.carrier_pose(kind, c, part == "CarrierRidden", lod), None


def _layout(kind, part):
    """Review layout: one row per type, parts side by side (x), types 30 m apart (y); the bullwheel sits on the
    base station it turns in."""
    row = list(k.TYPES).index(kind)
    x = {"BaseStation": 0, "TopStation": 12, "Bullwheel": 0, "PoleFoundation": 22, "PoleMast": 22, "PoleHead": 22,
         "CarrierHead": 28, "CarrierRod": 29, "CarrierEnd": 30, "CarrierEmpty": 32, "CarrierRidden": 34}[part]
    z = {"PoleHead": 6.0, "CarrierHead": 7.0, "CarrierRod": 7.0, "CarrierEnd": 7.0, "CarrierEmpty": 7.0,
         "CarrierRidden": 7.0}.get(part, 0.0)
    return Vector((x, -30.0 * row, z))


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
        print(f"[tow] {name}: {bad} untagged faces")
    obj = dk.to_object(bm, name, root, col)
    mb.finish(obj)
    lsk.apply_glyphs(obj)
    cap = mb.split_snow(obj) if split else None
    roof_first(obj)
    if bake:
        mb.bake_ao(obj, cap, ground=ground, samples=32)
    return obj, cap


def build_all(bake=True):
    """Every part of both kits, LOD0 and LOD1, laid out for review in the TowLifts collection."""
    col = _collection(COLLECTION)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for kind in k.TYPES:
        for part in PARTS:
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
            if part == "PoleMast":
                root.scale = (1, 1, 5.0)   # review only: a 6 m pole (mast 5 m + head drop 1 m)
    show(0)
    return [o.name for o in col.objects if o.type == "EMPTY"]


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


def measurements(kind):
    g = k.TYPES[kind]["gauge"]
    wheel = bpy.data.objects[name_of(kind, "Bullwheel", 0)]
    radii = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices]
    groove = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices if abs(v.co.z - k.WHEEL_HEIGHT) < 1e-4
              and math.hypot(v.co.x, v.co.y) > g / 2 - 0.1]
    head = bpy.data.objects[name_of(kind, "PoleHead", 0)]
    tops = [v.co for v in head.data.vertices if v.co.z > -0.1]
    end = bpy.data.objects[name_of(kind, "CarrierEnd", 0)]
    ridden = bpy.data.objects[name_of(kind, "CarrierRidden", 0)]
    empty = bpy.data.objects[name_of(kind, "CarrierEmpty", 0)]
    base = bpy.data.objects[name_of(kind, "BaseStation", 0)]
    lo = [min(v.co[i] for v in base.data.vertices) for i in range(3)]
    hi = [max(v.co[i] for v in base.data.vertices) for i in range(3)]
    in_wheel = sum(1 for st in STATIONS for v in bpy.data.objects[name_of(kind, st, 0)].data.vertices
                   if abs(v.co.z - k.WHEEL_HEIGHT) < 0.12 and 0.5 < math.hypot(v.co.x, v.co.y) < 1.7)
    return {
        "gauge": g,
        "groove diameter (rim - 6 cm)": round(2 * (max(radii) - 0.06), 3),
        "groove radius in the mesh": round(min(groove), 3) if groove else None,
        "sheaves at x": (round(sum(p.x for p in tops if p.x < 0) / max(1, sum(1 for p in tops if p.x < 0)), 3),
                         round(sum(p.x for p in tops if p.x > 0) / max(1, sum(1 for p in tops if p.x > 0)), 3)),
        "sheave tops z": round(max(p.z for p in tops), 3),
        "disc/bar width": round(end.dimensions.x, 3),
        "ridden lowest point above ground (6 m cable)": round(6.0 + min(v.co.z for v in ridden.data.vertices), 3),
        "empty lowest point below the cable": round(-min(v.co.z for v in empty.data.vertices), 3),
        "base station x / y / z range": tuple((round(a, 2), round(b, 2)) for a, b in zip(lo, hi)),
        "station vertices inside the wheel ring": in_wheel,
    }


def materials():
    names = set()
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH":
            names |= {m.name for m in o.data.materials if m}
    return sorted(names)


def report():
    lines = []
    ok = True
    for kind in k.TYPES:
        lines.append(f"== {kind} (gauge {k.TYPES[kind]['gauge']} m, frames {k.TYPES[kind]['colour']}) ==")
        for key, value in measurements(kind).items():
            lines.append(f"  {key:46s} {value}")
        for part in PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            lines.append(f"  {part:16s} LOD0 {t0:5d}  LOD1 {t1:4d}  ({t1 / max(t0, 1):4.0%})")
        groups = {"station": [(p, "Bullwheel") for p in STATIONS], "pole": [POLE], "carrier": [(p,) for p in CARRIERS]}
        for group, sets in groups.items():
            for parts in sets:
                t0 = sum(_tris(kind, p, 0) for p in parts)
                t1 = sum(_tris(kind, p, 1) for p in parts)
                good = t0 <= BUDGET[group] and t1 <= 0.3 * t0
                ok &= good
                lines.append(f"  check {group:8s} {'+'.join(parts):40s} LOD0 {t0:5d} <= {BUDGET[group]:5d} "
                             f"(target {TARGET[group]}), LOD1 {t1:4d} <= 30% ({t1 / t0:.0%})  {'ok' if good else 'OVER'}")
        m = measurements(kind)
        pivots = (abs(m["groove diameter (rim - 6 cm)"] - m["gauge"]) < 0.01 and abs(m["sheave tops z"]) < 0.01
                  and abs(m["sheaves at x"][1] - m["gauge"] / 2) < 0.01 and m["station vertices inside the wheel ring"] == 0
                  and 0.55 <= m["ridden lowest point above ground (6 m cable)"] <= 0.9)
        ok &= pivots
        lines.append(f"  pivot and contact checks {'ok' if pivots else 'FAIL'}")
    st = _tris("TBar", "BaseStation", 0) + _tris("TBar", "TopStation", 0) + 2 * _tris("TBar", "Bullwheel", 0)
    pole = sum(_tris("TBar", p, 0) for p in POLE)
    carrier = max(_tris("TBar", "CarrierEmpty", 0), _tris("TBar", "CarrierRidden", 0))
    total = st + 57 * pole + 150 * carrier + 2000
    ok &= total <= 95000
    lines.append(f"longest T-bar at full detail: {st} + 57 x {pole} + 150 x {carrier} + 2000 = {total} (spec <= 95,000)")
    mats = materials()
    shared = all(n.startswith("MogulDetail") for n in mats)
    ok &= shared
    lines.append(f"materials: {', '.join(mats)}  {'shared only' if shared else 'NOT SHARED'}")
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


# --- review -----------------------------------------------------------------------------------------------------


def _pole_review_root(kind):
    """Poles of 4.5 and 10 m side by side (mast Detail v rescaled as the game does) and the carriers, for review."""
    col = _collection(COLLECTION)
    root = bpy.data.objects.new(f"TowLift_{kind}_PoleReview", None)
    col.objects.link(root)
    root.location = (60.0, -30.0 * list(k.TYPES).index(kind), 0.0)
    made = []
    for i, height in enumerate((4.5, 10.0)):
        x = i * 4.0
        for part in POLE:
            for lod in (0, 1):
                src = bpy.data.objects[name_of(kind, part, lod)]
                me = src.data.copy()
                ob = bpy.data.objects.new(f"PR_{kind}_{part}_{i}_LOD{lod}", me)
                col.objects.link(ob)
                ob.parent = root
                if part == "PoleMast":
                    ob.location = (x, 0, 0)
                    ob.scale = (1, 1, height - k.HEAD_DROP)
                    uv1 = me.uv_layers.get(mb.DETAIL_UV)
                    for d in uv1.data:
                        d.uv = (d.uv[0], d.uv[1] * (height - k.HEAD_DROP))
                elif part == "PoleHead":
                    ob.location = (x, 0, height)
                else:
                    ob.location = (x, 0, 0)
                made.append(ob)
        for j, part in enumerate(CARRIERS):
            for lod in (0, 1):
                src = bpy.data.objects[name_of(kind, part, lod)]
                ob = bpy.data.objects.new(f"PR_{kind}_{part}_{i}_LOD{lod}", src.data)
                col.objects.link(ob)
                ob.parent = root
                ob.location = (8.0 + 1.5 * j + 3 * i, 0, 6.0 if part == "CarrierRidden" else 3.0)
                made.append(ob)
    bpy.context.view_layer.update()
    return root, made


def review_all():
    import review_kit
    area = os.path.join("lifts", "tow")
    out = {}
    for kind in k.TYPES:
        for station in STATIONS:
            root = bpy.data.objects[name_of(kind, station)]
            wheel = bpy.data.objects[name_of(kind, "Bullwheel")]
            saved = (wheel.parent, wheel.location.copy())
            wheel.parent = root
            wheel.location = (0.0, 0.0, 0.0)
            try:
                res = review_kit.review(root, "tow-station", area=area, model=name_of(kind, station), glow=False)
            finally:
                wheel.parent, wheel.location = saved
            out[name_of(kind, station)] = res.get("triangles", "")
        root, made = _pole_review_root(kind)
        try:
            review_kit.review(root, "tow-pole", area=area, model=f"TowLift_{kind}_Poles", night=False, report=False,
                              glow=False)
        finally:
            for o in made:
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.objects.remove(root, do_unlink=True)
    return out


def render_sheet(path=os.path.join(HERE, "station_kit_parts.png")):
    """The parts sheet of the shared station kit (task 2.2): each part once, side by side, with its triangles."""
    import review_kit
    col = _collection("StationKitSheet")
    root = bpy.data.objects.new("StationKitSheet", None)
    col.objects.link(root)
    parts = []

    def add(name, build):
        bm = dk.new_bmesh()
        sign = dk.new_bmesh()
        build(bm, sign)
        n = len(sign.faces)
        if n:
            for f in list(sign.faces):
                pass
        obj, cap = finish_object(bm, f"Kit_{name}_LOD0", root, col, False, True, True)
        tris = mb.triangles(obj) + (mb.triangles(cap) if cap else 0)
        if n:
            so, _ = finish_object(sign, f"Kit_{name}_Sign_LOD0", root, col, False, False, False)
            so.location = obj.location
            tris += mb.triangles(so)
        else:
            sign.free()
        parts.append((name, obj, cap, tris))

    add("concrete_base", lambda b, s: lsk.concrete_base(b, (0, 0, 0), (2.4, 1.6, 0.5), steps=[("front", 1.2, 1.0)]))
    add("frame_member", lambda b, s: lsk.frame_member(b, (0, 0.5, 0.2), (3.0, 0.5, 0.2), 0.3, 0.3, ("lift-orange", "metal")))
    add("housing", lambda b, s: lsk.housing(b, (0, 0, 0), (1.2, 1.0, 0.8), ("slate", "metal")))
    add("operator_hut", lambda b, s: (lsk.operator_hut(b, 0, 2.6, 0, 2.4, 0.0, door_side="front", windows=("front", "right")),
                                      lsk.unlit(b)))
    add("ramp", lambda b, s: lsk.ramp(b, (1.0, 0.0), (1.0, 3.5), 2.0, 0.45, 0.3, rails=("right", "left")))
    add("maze", lambda b, s: lsk.maze(b, 0, 2.8, 0, 3))
    add("lift_sign", lambda b, s: lsk.lift_sign(b, s, 0.5, 0.0))
    add("number_plate", lambda b, s: lsk.number_plate(b, s, 0.2, 0.0, 1.0))
    x = 0.0
    lines = ["Shared lift-station kit (art/blender/lifts/lift_station_kit.py), LOD0 triangles incl. Heavy snow:"]
    for name, obj, cap, tris in parts:
        lo = min(v.co.x for v in obj.data.vertices)
        hi = max(v.co.x for v in obj.data.vertices)
        for o in [obj, cap] + [c for c in root.children if c.name == f"Kit_{name}_Sign_LOD0"]:
            if o is not None:
                o.location = (x - lo, 0, 0)
        x += hi - lo + 1.5
        lines.append(f"  {name:14s} {tris:6d}")
    bpy.context.view_layer.update()
    text = "\n".join(lines)
    with open(os.path.join(HERE, "station_kit_parts.txt"), "w", newline="\n") as fh:
        fh.write(text + "\n")
    print(text)
    for o in bpy.context.scene.objects:
        o.hide_render = o not in [root, *root.children_recursive]
    res = review_kit.review(root, "tow-station", area=os.path.join("lifts", "tow"), model="StationKitSheet",
                            night=False, report=False, glow=False)
    return res, text


# --- export -----------------------------------------------------------------------------------------------------


def export_all():
    """One FBX per part and type into Content/Models/Lifts/Tow (root moved to the origin; detail slots merged)."""
    import build_apartments as ba
    col = bpy.data.collections[COLLECTION]
    for o in col.all_objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind in k.TYPES:
        for part in PARTS:
            root = bpy.data.objects[name_of(kind, part)]
            saved_loc, saved_scale = root.location.copy(), root.scale.copy()
            root.location = (0.0, 0.0, 0.0)
            root.scale = (1.0, 1.0, 1.0)
            bpy.context.view_layer.update()
            kids = [c for c in root.children_recursive if c.type == "MESH"]
            slots = [ba.merge_detail_slots(m) for m in kids]
            try:
                paths.append(mb.export_fbx(root.name, EXPORT_FOLDER))
            finally:
                for m, s in zip(kids, slots):
                    ba.restore_slots(m, s)
                root.location, root.scale = saved_loc, saved_scale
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
    if "--sheet" in a:
        render_sheet()
    if "--review" in a:
        print("REVIEW", review_all())
    if "--no-export" not in a:
        print("EXPORT", len(export_all()))
    if "--no-save" not in a:
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
