"""Builds, reports, reviews and exports the gondola kit at the detail level (game-art-detail-gondolas 1.1-4.3).

Headless (regenerates gondola_lifts.blend, report.txt and the FBX files in Content/Models/Lifts/Gondola):
    blender -b --factory-startup --python art/blender/lifts/gondola/build_gondola.py
        [-- --no-bake --no-export --no-save --review [Eight Ten] --old <previous kit .blend> --types Eight,Ten]

`--types` builds (and exports) only those types, to keep one run under the time limit; the blend is only saved when
every type is built. Parts are empties Gondola_{Type}_{Part} with children ..._LOD0 and ..._LOD1, finished through the
foundation (palette UV, Detail UV in metres, baked AO, MogulDetail_* materials, roofs on MogulDetailRoof). Hall and
cabin glazing take the shared see-through MogulCabinGlass slot, the cabin body below the windows its own
MogulCabinBody slot (on the first cabin colour swatch; Unity remaps it to the palette detail material). Stations also
carry ..._SnowCap_LOD0/1 (Heavy snow: the roof cap with its lip, icicles, banks, rolls on railings, maze and sign) and
..._Sign_LOD0/1 (the lift sign's number quads, which the game re-points at the lift's number); the base station carries
ParkingSlot_1..8 empties and the cabins SitPoint_01..n. Towers: the fixed-grip kit's foundation and the detachable
kit's wide mast segment (exported by those kits) under this kit's heads.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
LIFTS = os.path.dirname(HERE)
ART = os.path.dirname(LIFTS)
for p in (HERE, LIFTS, os.path.join(LIFTS, "chair"), os.path.join(LIFTS, "detachable"), ART,
          os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import chair_kit as ck  # noqa: E402
import detach_kit as dtk  # noqa: E402
import detail_kit as dk  # noqa: E402
import gondola_kit as k  # noqa: E402
import lift_station_kit as lsk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "GondolaLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Gondola")
BLEND = os.path.join(HERE, "gondola_lifts.blend")

STATIONS = ("BaseStation", "TopStation", "MidStation")
STATION_PARTS = STATIONS + ("Bullwheel",)
TOWER_PARTS = ("TowerHead_Support", "TowerHead_Compression")
CABIN_PARTS = k.CABIN_PARTS
TYPE_PARTS = STATION_PARTS + TOWER_PARTS + CABIN_PARTS
IN_AIR = ("Bullwheel",) + TOWER_PARTS + CABIN_PARTS

# look-and-feel §5 (mb.BUDGETS gondola-*), design D3: base or top station incl. its bullwheel, snow and sign 24,000;
# mid-station 20,000; a 40 m tower incl. head and foundation 2,400; a cabin in each pose 1,400; LOD1 30 %.
STATION_CAP = mb.lod_budget("gondola-station", 0)
MID_CAP = 20000
TOWER_CAP = mb.lod_budget("gondola-tower", 0)
CABIN_CAP = mb.lod_budget("gondola-cabin", 0)
CABIN_WIDTHS = {"Eight": (1.9, 2.2), "Ten": (2.2, 2.5)}
LOD1_SHARE = 0.3
LINE_CAP = 340000
TEN_LINE = {"towers": 16, "cabins": 166, "cable": 1200}   # the synthetic 5,000 m Gondola 10 of GondolaSandboxReview

# Parts named in the design (D2, D6) and look-and-feel §7.2 that each station must have built.
STATION_REQUIRED = {
    "BaseStation": ("hall glazing", "portal frame", "plinth", "roof", "rail", "conveyor tyres", "parking rail",
                    "platform", "turnstiles", "mezzanine", "control room", "drive motor", "machine room", "steps",
                    "ramps", "maze", "operator cabin", "lift sign"),
    "TopStation": ("hall glazing", "portal frame", "plinth", "roof", "rail", "conveyor tyres", "platform",
                   "turnstiles", "tensioning carriage", "mezzanine", "steps", "ramps", "maze", "operator cabin",
                   "lift sign"),
    "MidStation": ("open sides", "portal frame", "plinth", "roof", "rails", "conveyor tyres", "line sheaves",
                   "platform", "turnstiles", "control room", "steps", "ramps", "lift sign"),
}


def name_of(kind, part, lod=None):
    base = f"Gondola_{part}" if kind is None else f"Gondola_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def _part(kind, part, lod):
    """(body bmesh, sign bmesh or None)."""
    spec = k.TYPES[kind]
    if part == "BaseStation":
        return k.base_station(spec, lod)
    if part == "TopStation":
        return k.top_station(spec, lod)
    if part == "MidStation":
        return k.mid_station(spec, lod)
    if part == "Bullwheel":
        return k.bullwheel(spec["gauge"], lod), None
    if part.startswith("TowerHead"):
        return k.tower_head(spec["gauge"], part.endswith("Compression"), lod), None
    return k.cabin(spec, part.endswith("Open"), lod), None


ROW = 100.0


def _layout(kind, part):
    """Review layout: one row per type 100 m apart; base, top and mid-station side by side, heads, cabins."""
    row = -ROW * list(k.TYPES).index(kind)
    if part in CABIN_PARTS:
        return Vector((230.0 + 6.0 * CABIN_PARTS.index(part), row, 5.0))
    x = {"BaseStation": 0.0, "Bullwheel": 0.0, "TopStation": 55.0, "MidStation": 115.0,
         "TowerHead_Support": 200.0, "TowerHead_Compression": 212.0}[part]
    return Vector((x, row, 12.0 if part in TOWER_PARTS else 0.0))


def triangulate(bm):
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")


def window_material():
    """Blender stand-in for MogulCabinGlass (Unity remaps it by name): blue-grey tint, see-through."""
    mat = bpy.data.materials.get(k.WINDOW_MATERIAL) or bpy.data.materials.new(k.WINDOW_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.08, 0.13, 0.18, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.38
    bsdf.inputs["Roughness"].default_value = 0.15
    for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(mat, attr, value)
        except (AttributeError, TypeError):
            pass
    return mat


def body_material():
    """MogulCabinBody: the metal detail review material again, so the body is its own submesh (Unity remaps it to the
    palette detail material)."""
    mat = bpy.data.materials.get(k.BODY_MATERIAL)
    if mat is None:
        mat = mb.detail_material("metal").copy()
        mat.name = k.BODY_MATERIAL
    return mat


def special_slots(obj):
    """Moves the faces flagged WINDOW_LAYER into a MogulCabinGlass slot and BODY_LAYER into a MogulCabinBody slot;
    drops unused slots."""
    mesh = obj.data
    for layer, make in ((k.WINDOW_LAYER, window_material), (k.BODY_LAYER, body_material)):
        attr = mesh.attributes.get(layer)
        if attr is None:
            continue
        flags = [a.value for a in attr.data]
        if not any(flags):
            continue
        mesh.materials.append(make())
        slot = len(mesh.materials) - 1
        for poly, f in zip(mesh.polygons, flags):
            if f:
                poly.material_index = slot
    mb._compact_materials(obj)


def finish_object(bm, name, root, col, bake, ground, split):
    triangulate(bm)
    bad = len(dk.untagged_faces(bm))
    if bad:
        print(f"[gondola] {name}: {bad} untagged faces")
    obj = dk.to_object(bm, name, root, col)
    mb.finish(obj)
    lsk.apply_glyphs(obj)
    cap = mb.split_snow(obj) if split else None
    special_slots(obj)
    if bake:
        mb.bake_ao(obj, cap, ground=ground, samples=32)
    return obj, cap


def parts(kinds=None):
    return [(kind, p) for kind in (kinds or k.TYPES) for p in TYPE_PARTS]


def build_all(bake=True, kinds=None):
    """Every part, LOD0 and LOD1, laid out for review in the GondolaLifts collection."""
    col = _collection(COLLECTION)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for name, make in (("ChairLift_Tower_Foundation", ck.tower_foundation), ("Detachable_Tower_MastSegment_L", dtk.tower_mast_segment_l)):
        if bpy.data.objects.get(f"{name}_LOD0") is None:
            for lod in (0, 1):
                finish_object(make(lod), f"{name}_LOD{lod}", None, _collection("GondolaTowerParts"), False, True, False)
    for kind, part in parts(kinds):
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = _layout(kind, part)
        for lod in (0, 1):
            body, sign = _part(kind, part, lod)
            if lod == 0 and part in STATIONS:
                root["parts"] = ",".join(k.LAST_PARTS)
            finish_object(body, name_of(kind, part, lod), root, col, bake, ground=part not in IN_AIR,
                          split=part in STATIONS)
            if sign is not None and len(sign.faces):
                finish_object(sign, f"{name_of(kind, part)}_Sign_LOD{lod}", root, col, False, False, False)
            elif sign is not None:
                sign.free()
        if part == "BaseStation":
            for i, p in enumerate(k.parking_slots(k.TYPES[kind])):
                e = bpy.data.objects.new(f"{name_of(kind, part)}_ParkingSlot_{i + 1}", None)
                col.objects.link(e)
                e.parent = root
                e.location = p
                e.empty_display_size = 0.3
        if part in CABIN_PARTS:
            for i, p in enumerate(k.sitting_points(k.TYPES[kind])):
                e = bpy.data.objects.new(f"{name_of(kind, part)}_SitPoint_{i + 1:02d}", None)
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


# --- report ---------------------------------------------------------------------------------------------------------


def _objs(kind, part, lod):
    root = bpy.data.objects[name_of(kind, part)]
    return [o for o in root.children if o.type == "MESH" and mb.lod_of(o.name) == lod]


def _tris(kind, part, lod):
    return sum(mb.triangles(o) for o in _objs(kind, part, lod))


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def _verts(obj, swatch=None):
    uv = obj.data.uv_layers["UVMap"].data
    want = mb.swatch_uv(swatch) if swatch else None
    out = []
    for poly in obj.data.polygons:
        if want is not None:
            l0 = poly.loop_indices[0]
            if abs(uv[l0].uv[0] - want[0]) > 1e-4 or abs(uv[l0].uv[1] - want[1]) > 1e-4:
                continue
        out.extend(Vector(obj.data.vertices[i].co) for i in poly.vertices)
    return out


def _rail_x(obj, y):
    """Centre x of the rail on each side where it crosses |y| (the detach/attach point)."""
    pts = [p for p in _verts(obj, k.RAIL[0]) if abs(abs(p.y) - abs(y)) < 0.01 and abs(p.z - k.RAIL_Z) < 0.2 and (p.y > 0) == (y > 0)]
    out = {}
    for side in (1, -1):
        xs = [p.x for p in pts if p.x * side > 0.5]
        out[side] = (min(xs) + max(xs)) / 2 if xs else float("nan")
    return out


def station_measurements(kind):
    spec = k.TYPES[kind]
    r = spec["gauge"] / 2
    rim = _verts(_mesh(kind, "Bullwheel", 0), "galvanised")
    groove = max(math.hypot(p.x, p.y) for p in rim) - 0.05
    out = {"bullwheel_diameter": 2 * groove, "r": r}
    for part, ys in (("BaseStation", (k.TERMINAL,)), ("TopStation", (-k.TERMINAL,)), ("MidStation", (-k.MID_HALF, k.MID_HALF))):
        obj = _mesh(kind, part, 0)
        out[part] = {
            "rail": {y: _rail_x(obj, y) for y in ys},
            "platform_top": max(p.z for p in _verts(obj, k.PLATFORM_TOP[0]) if abs(p.x) > 0.5 or part == "MidStation"),
            "rail_z": max(p.z for p in _verts(obj, k.RAIL[0])) - 0.11,
            "parts": [p for p in bpy.data.objects[name_of(kind, part)].get("parts", "").split(",") if p],
        }
    return out


def _foundation(lod):
    return mb.triangles(bpy.data.objects[f"ChairLift_Tower_Foundation_LOD{lod}"])


def _mast(lod):
    return mb.triangles(bpy.data.objects[f"Detachable_Tower_MastSegment_L_LOD{lod}"])


def tower_tris(kind, height, lod=0, head="Support"):
    """Foundation (fixed-grip kit) + (height - 2) wide mast segments (detachable kit) + this type's head."""
    return _foundation(lod) + (height - k.HEAD_OFFSET) * _mast(lod) + _tris(kind, f"TowerHead_{head}", lod)


def _slot_verts(obj, material):
    names = [m.name for m in obj.data.materials]
    if material not in names:
        return []
    slot = names.index(material)
    return [Vector(obj.data.vertices[i].co) for p in obj.data.polygons if p.material_index == slot for i in p.vertices]


def cabin_and_tower_checks(kind, spec, check, lines):
    r = spec["gauge"] / 2
    for head in ("Support", "Compression"):
        rubber = _verts(_mesh(kind, f"TowerHead_{head}", 0), "rubber")
        xs = sorted({round(abs(p.x), 3) for p in rubber})
        centre = (min(xs) + max(xs)) / 2
        zs = [p.z for p in rubber]
        # The cable rests on the sheave rims: their bottom (compression) or top (support) is at the pivot height.
        touch = min(zs) if head == "Compression" else max(zs)
        check(abs(centre - r) <= 0.01 and abs(touch) <= 0.03,
              f"TowerHead_{head}: sheaves at x = +-{centre:.3f} m, cable side of the rims at z = {touch:+.3f} m (cable point 0)")
        t0, t1 = _tris(kind, f"TowerHead_{head}", 0), _tris(kind, f"TowerHead_{head}", 1)
        check(t1 <= LOD1_SHARE * t0, f"TowerHead_{head}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
    for height in (k.TOWER_MIN, k.TOWER_MAX):
        for head in ("Support", "Compression"):
            t, t1 = tower_tris(kind, height, 0, head), tower_tris(kind, height, 1, head)
            check(t <= TOWER_CAP and t1 <= LOD1_SHARE * t, f"{height} m tower ({head.lower()}): LOD0 {t} <= {TOWER_CAP}, "
                  f"LOD1 {t1} ({t1 / t:.0%}); the same head mesh at every height")
    lo, hi = CABIN_WIDTHS[kind]
    for part in CABIN_PARTS:
        obj = _mesh(kind, part, 0)
        body = _slot_verts(obj, k.BODY_MATERIAL)
        glass = _slot_verts(obj, k.WINDOW_MATERIAL)
        hull = [p for p in body + glass if abs(p.x) < spec["width"] / 2 + 0.005]
        width = max(p.x for p in hull) - min(p.x for p in hull)
        check(lo <= width <= hi, f"{part}: cabin {width:.2f} m wide (spec {lo}-{hi})")
        everything = [Vector(v.co) for v in obj.data.vertices]
        extent = max(p.x for p in everything) - min(p.x for p in everything)
        check(spec["gauge"] - extent >= 1.5, f"{part}: passing cabins {spec['gauge'] - extent:.2f} m apart (>= 1.5)")
        floor = -k.GRIP_TO_FLOOR
        ceiling = min(p.z for p in _slot_verts(obj, mb.DETAIL_ROOF_MATERIAL))
        check(2.2 <= ceiling - floor <= 2.5, f"{part}: {ceiling - floor:.2f} m from the floor to the roof at the door (2.2-2.5)")
        t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
        check(t0 <= CABIN_CAP, f"{part}: LOD0 {t0} <= {CABIN_CAP}")
        check(t1 <= LOD1_SHARE * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
        for lod in (0, 1):
            slots = [m.name for m in _mesh(kind, part, lod).data.materials]
            check(k.BODY_MATERIAL in slots and k.WINDOW_MATERIAL in slots and mb.DETAIL_ROOF_MATERIAL in slots,
                  f"{part} LOD{lod}: slots {slots} (body for the colour, windows, roof)")
        points = [o for o in bpy.data.objects[name_of(kind, part)].children if "SitPoint" in o.name]
        per_bench = {}
        for o in points:
            per_bench[o.location.y > 0] = per_bench.get(o.location.y > 0, 0) + 1
        check(len(points) == spec["seats"] and set(per_bench.values()) == {spec["seats"] // 2},
              f"{part}: {len(points)} sitting points, {sorted(per_bench.values())} per bench")
        body_uv = {tuple(round(c, 4) for c in obj.data.uv_layers["UVMap"].data[li].uv) for p in obj.data.polygons
                   if obj.data.materials[p.material_index].name == k.BODY_MATERIAL for li in p.loop_indices}
        check(body_uv == {tuple(round(c, 4) for c in mb.swatch_uv(k.CABIN_COLOURS[0]))},
              f"{part}: body UV0 on the first cabin colour swatch only")
    # Door opening: between the leaves' inner edges with the doors open, the frame free of the cabin wall.
    hw = spec["width"] / 2
    leaves = [p for p in _slot_verts(_mesh(kind, "Cabin_DoorsOpen", 0), k.BODY_MATERIAL) if p.x > hw + 0.02]
    inner = min(p.y for p in leaves if p.y > 0) - max(p.y for p in leaves if p.y < 0)
    check(inner >= 0.9, f"doors open: {inner:.2f} m clear opening (>= 0.9)")
    closed = [p for p in _slot_verts(_mesh(kind, "Cabin_DoorsClosed", 0), k.BODY_MATERIAL) if hw < p.x < hw + 0.05]
    check(closed and min(p.y for p in closed) <= -k.DOOR_HALF + 1e-3 and max(p.y for p in closed) >= k.DOOR_HALF - 1e-3,
          "doors closed: the leaves fill the opening")


def materials():
    names = set()
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH":
            names |= {m.name for m in o.data.materials if m}
    return sorted(names)


def report(kinds=None):
    lines = ["Gondola kit report (game-art-detail-gondolas 1.1-2.3)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  FAIL ") + text)

    lines.append(f"  --   Tower_Foundation (fixed-grip kit): LOD0 {_foundation(0)}, LOD1 {_foundation(1)}; "
                 f"Tower_MastSegment_L (detachable kit): LOD0 {_mast(0)}, LOD1 {_mast(1)}")
    floor = k.CABLE_HEIGHT - k.GRIP_TO_FLOOR
    for kind in kinds or k.TYPES:
        spec = k.TYPES[kind]
        lines.append(f"{kind} (gauge {spec['gauge']} m, {spec['seats']} seats)")
        m = station_measurements(kind)
        r = m["r"]
        check(abs(m["bullwheel_diameter"] - spec["gauge"]) <= 0.01, f"bullwheel diameter {m['bullwheel_diameter']:.3f} m = gauge")
        for part in STATIONS:
            pm = m[part]
            for y, sides in pm["rail"].items():
                check(all(abs(sides[s] - s * r) <= 0.01 for s in (1, -1)),
                      f"{part}: rail at y = {y:+.0f} m on x = {sides[1]:+.3f} / {sides[-1]:+.3f} (cable line +-{r:.2f})")
            check(abs(pm["rail_z"] - k.RAIL_Z) < 0.02, f"{part}: rail level at {pm['rail_z']:.2f} m (cable {k.CABLE_HEIGHT} m + 0.45)")
            check(abs(pm["platform_top"] - floor) <= 0.05,
                  f"{part}: platform top {pm['platform_top']:.3f} m, cabin floor {floor:.3f} m (grip {k.CABLE_HEIGHT} - {k.GRIP_TO_FLOOR}), "
                  f"difference {abs(pm['platform_top'] - floor):.3f} <= 0.05")
            missing = [n for n in STATION_REQUIRED[part] if n not in pm["parts"]]
            check(not missing, f"{part}: parts {', '.join(pm['parts'])}" + (f" MISSING {missing}" if missing else ""))
        mid = _mesh(kind, "MidStation", 0)
        check(not any(abs(p.z - k.CABLE_HEIGHT) < 0.2 for p in _verts(mid, "galvanised")), "MidStation: no bullwheel")
        slots = [o for o in bpy.data.objects[name_of(kind, "BaseStation")].children if "ParkingSlot" in o.name]
        check(len(slots) == 8, f"BaseStation: {len(slots)} parking slots on the parking rail")
        w0, w1 = _tris(kind, "Bullwheel", 0), _tris(kind, "Bullwheel", 1)
        for part in STATION_PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            b0, b1 = mb.triangles(_mesh(kind, part, 0)), mb.triangles(_mesh(kind, part, 1))
            if part in ("BaseStation", "TopStation"):
                check(t0 + w0 <= STATION_CAP, f"{part}: LOD0 {t0} + wheel {w0} = {t0 + w0} <= {STATION_CAP} (incl. snow and sign; body {b0})")
                check(t1 + w1 <= LOD1_SHARE * (t0 + w0), f"{part}: LOD1 {t1 + w1} ({(t1 + w1) / (t0 + w0):.0%})")
            elif part == "MidStation":
                check(t0 <= MID_CAP, f"{part}: LOD0 {t0} <= {MID_CAP} (incl. snow and sign; body {b0})")
                check(t1 <= LOD1_SHARE * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%})")
            else:
                check(t1 <= LOD1_SHARE * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
        cabin_and_tower_checks(kind, spec, check, lines)
    if "Ten" in (kinds or k.TYPES):
        q = "Ten"
        st = sum(_tris(q, p, 0) for p in STATIONS) + 2 * _tris(q, "Bullwheel", 0)
        cab = max(_tris(q, p, 0) for p in CABIN_PARTS)
        tower = tower_tris(q, 20)
        total = st + TEN_LINE["towers"] * tower + TEN_LINE["cabins"] * cab + TEN_LINE["cable"]
        check(total <= LINE_CAP, f"5,000 m Gondola 10 with a mid-station at full detail (estimate: every tower 20 m, every "
              f"cabin LOD0): {st} + {TEN_LINE['towers']} x {tower} + {TEN_LINE['cabins']} x {cab} + {TEN_LINE['cable']} = "
              f"{total} <= {LINE_CAP}")
    mats = materials()
    check(all(n.startswith("MogulDetail") or n in (k.WINDOW_MATERIAL, k.BODY_MATERIAL) for n in mats),
          f"materials {', '.join(mats)}")
    missing = [o.name for o in bpy.data.collections[COLLECTION].all_objects if o.type == "MESH"
               and (o.data.uv_layers.get(mb.DETAIL_UV) is None or o.data.color_attributes.get(mb.AO_COLOUR) is None)]
    check(not missing, f"Detail UV and AO colour on every mesh{' MISSING ' + ', '.join(missing[:6]) if missing else ''}")
    lit = sum(1 for o in bpy.data.collections[COLLECTION].all_objects if o.type == "MESH"
              and o.data.attributes.get(dk.NIGHT_KIND_LAYER) is not None
              and any(a.value for a in o.data.attributes[dk.NIGHT_KIND_LAYER].data))
    check(lit == 0, f"{lit} objects tagged for night lights (stations, towers and cabins stay dark, window seed 0)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME CHECKS FAILED")
    return "\n".join(lines)


# --- review ---------------------------------------------------------------------------------------------------------


def _copy(src, parent, col, name, location, rotation_z=0.0):
    ob = bpy.data.objects.new(name, src.data)
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    ob.rotation_euler = (0.0, 0.0, rotation_z)
    return ob


def load_old(path=BLEND):
    """Appends the previous (committed) kit's stations, wheels, heads and cabins (LOD0) as objects for the old views."""
    if not os.path.exists(path):
        return {}
    wanted = [name_of(kind, p, 0) for kind in k.TYPES for p in TYPE_PARTS]
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in wanted]
    col = _collection("GondolaOld")
    for img in bpy.data.images:
        if img.source == "FILE" and "palette" in img.name.lower():
            img.filepath = mb.PALETTE_PNG
            img.reload()
    out = {}
    for ob in dst.objects:
        if ob is None:
            continue
        ob.parent = None
        col.objects.link(ob)
        ob.hide_render = True
        out[ob.name.split(".")[0]] = ob
    return out


def old_root(kind, part, old, with_wheel):
    body = old.get(name_of(kind, part, 0))
    if body is None:
        return None
    col = _collection("GondolaOld")
    root = bpy.data.objects.new(f"Old_{kind}_{part}", None)
    col.objects.link(root)
    root.location = bpy.data.objects[name_of(kind, part)].location
    _copy(body, root, col, f"Old_{kind}_{part}_0_LOD0", (0, 0, 0))
    wheel = old.get(name_of(kind, "Bullwheel", 0)) if with_wheel else None
    if wheel is not None:
        _copy(wheel, root, col, f"Old_{kind}_{part}_1_LOD0", (0, 0, 0))
    return root


def line_review_root(kind):
    """Towers of 8 m and 40 m with the support head and a 12 m compression tower (segments stacked unscaled, as the
    game does), a cabin under each head, both cabins in both door poses and the closed cabin in all six colours."""
    col = _collection(COLLECTION)
    root = bpy.data.objects.new(f"Gondola_{kind}_Line", None)
    col.objects.link(root)
    root.location = (320.0, -ROW * list(k.TYPES).index(kind), 0.0)
    r = k.TYPES[kind]["gauge"] / 2
    made = []
    for lod in (0, 1):
        for i, (height, head) in enumerate(((8, "Support"), (40, "Support"), (12, "Compression"))):
            x = i * 14.0
            made.append(_copy(bpy.data.objects[f"ChairLift_Tower_Foundation_LOD{lod}"], root, col, f"GR_{kind}_{i}_F_LOD{lod}", (x, 0, 0)))
            for s in range(height - k.HEAD_OFFSET):
                made.append(_copy(bpy.data.objects[f"Detachable_Tower_MastSegment_L_LOD{lod}"], root, col,
                                  f"GR_{kind}_{i}_S{s}_LOD{lod}", (x, 0, s)))
            made.append(_copy(_mesh(kind, f"TowerHead_{head}", lod), root, col, f"GR_{kind}_{i}_H_LOD{lod}", (x, 0, height)))
            made.append(_copy(_mesh(kind, "Cabin_DoorsClosed", lod), root, col, f"GR_{kind}_{i}_C_LOD{lod}", (x + r, 3.0, height)))
        for j, part in enumerate(CABIN_PARTS):
            made.append(_copy(_mesh(kind, part, lod), root, col, f"GR_{kind}_{part}_LOD{lod}", (46.0 + 4.0 * j, 0, 5.0)))
    for c, colour in enumerate(k.CABIN_COLOURS):
        src = _mesh(kind, "Cabin_DoorsClosed", 0)
        ob = _copy(src, root, col, f"GR_{kind}_Colour{c}_LOD0", (56.0 + 3.2 * c, 0, 5.0))
        ob.data = src.data.copy()
        slot = [m.name for m in ob.data.materials].index(k.BODY_MATERIAL)
        mb.paint(ob, colour, faces={p.index for p in ob.data.polygons if p.material_index == slot})
        made.append(ob)
    bpy.context.view_layer.update()
    return root, made


def review_all(kinds=None, old_blend=BLEND):
    import review_kit
    area = os.path.join("lifts", "gondola")
    old = load_old(old_blend)
    out = {}
    for kind in kinds or k.TYPES:
        for part in STATIONS:
            root = bpy.data.objects[name_of(kind, part)]
            wheel = bpy.data.objects[name_of(kind, "Bullwheel")]
            saved = (wheel.parent, wheel.location.copy())
            with_wheel = part != "MidStation"
            if with_wheel:
                wheel.parent = root
                wheel.location = (0.0, 0.0, 0.0)
            bpy.context.view_layer.update()
            o = old_root(kind, part, old, with_wheel)
            try:
                res = review_kit.review(root, "gondola-station", old=o, area=area, model=name_of(kind, part), glow=False)
            finally:
                wheel.parent, wheel.location = saved
            out[name_of(kind, part)] = res.get("triangles", "")
        root, made = line_review_root(kind)
        try:
            review_kit.review(root, "gondola-tower", area=area, model=f"Gondola_{kind}_Line", night=False, report=False,
                              glow=False)
        finally:
            for o in made:
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.objects.remove(root, do_unlink=True)
    old_col = bpy.data.collections.get("GondolaOld")
    if old_col is not None:
        for o in list(old_col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old_col)
    for lib in list(bpy.data.libraries):
        bpy.data.libraries.remove(lib)
    bpy.data.orphans_purge(do_recursive=True)
    return out


# --- export ---------------------------------------------------------------------------------------------------------


def merge_slots(obj):
    """For the export only: every MogulDetail_<kind> slot becomes one MogulDetail_plain slot; the slot order is the
    detail slot, the roof, the glass, the body (whichever the object has), so every cabin imports as palette 0, roof 1,
    windows 2, body 3. Returns what restore needs."""
    mesh = obj.data
    mats = list(mesh.materials)
    indices = [p.material_index for p in mesh.polygons]
    names = [m.name if m else "" for m in mats]
    special = {mb.DETAIL_ROOF_MATERIAL: 1, k.WINDOW_MATERIAL: 2, k.BODY_MATERIAL: 3}
    group = [special.get(n, 0) for n in names]
    used = sorted({group[i] for i in indices})
    order = {g: n for n, g in enumerate(used)}
    first = {}
    for i, g in enumerate(group):
        first.setdefault(g, mats[i])
    mesh.materials.clear()
    for g in used:
        mesh.materials.append(mb.detail_material("plain") if g == 0 else first[g])
    for p, i in zip(mesh.polygons, indices):
        p.material_index = order[group[i]]
    return mats, indices


def restore_slots(obj, saved):
    mats, indices = saved
    mesh = obj.data
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, i in zip(mesh.polygons, indices):
        p.material_index = i


def export_all(kinds=None):
    """One FBX per part into Content/Models/Lifts/Gondola (root moved to the origin; detail slots merged; no face lit at
    night: dark, window seed 0)."""
    col = bpy.data.collections[COLLECTION]
    for o in col.all_objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, part in parts(kinds):
        root = bpy.data.objects[name_of(kind, part)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        kids = [c for c in root.children_recursive if c.type == "MESH"]
        slots = [merge_slots(m) for m in kids]
        try:
            paths.append(mb.export_fbx(root.name, EXPORT_FOLDER, dark=True))
        finally:
            for m, s in zip(kids, slots):
                restore_slots(m, s)
            root.location = saved
    show(0)
    return paths


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    kinds = None
    if "--types" in a:
        kinds = [t for t in a[a.index("--types") + 1].split(",") if t in k.TYPES]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a, kinds=kinds)
    rep = report(kinds)
    name = "report.txt" if not kinds or len(kinds) == len(k.TYPES) else f"report_{'_'.join(kinds)}.txt"
    with open(os.path.join(HERE, name), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        rk = list(dict.fromkeys(x for x in a if x in k.TYPES and a[a.index(x) - 1] != "--types"))
        print("REVIEW", review_all(rk or kinds, a[a.index("--old") + 1] if "--old" in a else BLEND))
    if "--no-export" not in a:
        print("EXPORT", len(export_all(kinds)))
    if "--no-save" not in a and (not kinds or len(kinds) == len(k.TYPES)):
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
