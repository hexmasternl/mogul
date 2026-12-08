"""Builds, reports, renders and exports the gondola kit (game-play-gondola-lift 3.1-3.2).

Headless (no MCP server needed):
    blender -b --factory-startup --python art/blender/lifts/gondola/build_gondola.py -- build report render export save
Any subset of the steps may be given; `build` is implied by the others. Parts are empties Gondola_{Type}_{Part} with
children ..._LOD0 and ..._LOD1 (the base station also carries ParkingSlot_1..8 empties).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.abspath(os.path.join(HERE, "..", ".."))
for p in (BLENDER, os.path.join(BLENDER, "lifts", "tow"), os.path.join(BLENDER, "lifts", "chair"),
          os.path.join(BLENDER, "lifts", "detachable"), HERE):
    if p not in sys.path:
        sys.path.insert(0, p)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import gondola_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402
import tow_kit as tk  # noqa: E402

COLLECTION = "GondolaLifts"
REVIEW = "GondolaReview"
EXPORT_FOLDER = os.path.join("Lifts", "Gondola")

STATION_PARTS = ("BaseStation", "TopStation", "MidStation", "Bullwheel")
TOWER_PARTS = ("TowerHead_Support", "TowerHead_Compression")
CABIN_PARTS = k.CABIN_PARTS
TYPE_PARTS = STATION_PARTS + TOWER_PARTS + CABIN_PARTS
SHARED_PARTS = ()

# Spec budgets (specs/gondola-models "Levels of detail and budgets"): base or top station 14,000 (with its bullwheel),
# mid-station 12,000. LOD1 is held to 30 % of LOD0, as for the other lift kits.
STATION_CAP = 14000
MID_CAP = 12000
TOWER_CAP = 1600              # a 40 m tower
CABIN_CAP = 700
CABIN_WIDTHS = {"Eight": (1.9, 2.2), "Ten": (2.2, 2.5)}
LOD1_SHARE = 0.3


def name_of(kind, part, lod=None):
    base = f"Gondola_{part}" if kind is None else f"Gondola_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def _clear(col):
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        if me.users == 0:
            bpy.data.meshes.remove(me)


def window_material():
    """Blender stand-in for MogulCabinGlass (Unity remaps it by name): blue-grey tint, see-through."""
    mat = bpy.data.materials.get(k.WINDOW_MATERIAL) or bpy.data.materials.new(k.WINDOW_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.08, 0.13, 0.18, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.35
    bsdf.inputs["Roughness"].default_value = 0.15
    for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(mat, attr, value)
        except (AttributeError, TypeError):
            pass
    return mat


def body_material():
    """MogulCabinBody: the palette again, so the cabin body is its own submesh (Unity remaps it to MogulPalette)."""
    mat = bpy.data.materials.get(k.BODY_MATERIAL)
    if mat is None:
        mat = mb.palette_material().copy()
        mat.name = k.BODY_MATERIAL
    return mat


def finish(name, bm, tags, parent, collection):
    """bmesh -> object: palette UVs per face; slots palette, then ROOF (MogulRoofSlate), WINDOW (MogulCabinGlass)
    and BODY (MogulCabinBody) where present. WINDOW faces carry the glass swatch UV, BODY faces the first cabin colour."""
    looks = [tags.get(f, k.STEEL) for f in bm.faces]
    me = bpy.data.meshes.get(name)
    if me is not None:
        bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    old = bpy.data.objects.get(name)
    if old is not None:
        bpy.data.objects.remove(old, do_unlink=True)
    obj = bpy.data.objects.new(name, me)
    collection.objects.link(obj)
    obj.parent = parent
    me.materials.append(mb.palette_material())
    swatch_of = {tk.ROOF: "slate", k.WINDOW: "glass", k.BODY: k.CABIN_COLOURS[0]}
    swatches = [swatch_of.get(s, s) for s in looks]
    for swatch in set(swatches):
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    for look, make in ((tk.ROOF, tk.roof_material), (k.WINDOW, window_material), (k.BODY, body_material)):
        if look in looks:
            me.materials.append(make())
            slot = len(me.materials) - 1
            for poly, s in zip(me.polygons, looks):
                if s == look:
                    poly.material_index = slot
    return obj


def _part_mesh(kind, part, lod):
    spec = k.TYPES[kind] if kind else None
    if part == "BaseStation":
        return k.base_station(spec, lod)
    if part == "TopStation":
        return k.top_station(spec, lod)
    if part == "MidStation":
        return k.mid_station(spec, lod)
    if part == "Bullwheel":
        return k.bullwheel(spec["gauge"], lod)
    if part.startswith("TowerHead"):
        return k.tower_head(spec["gauge"], part.endswith("Compression"), lod)
    if part in CABIN_PARTS:
        return k.cabin(spec, part.endswith("Open"), lod)
    raise KeyError(part)


ROW = 100.0


def _layout(kind, part):
    """Review layout: one row per type 100 m apart; base, top and mid-station side by side."""
    if kind is None:
        return Vector((-30.0, 0.0, 0.0))
    row = -ROW * list(k.TYPES).index(kind)
    if part in CABIN_PARTS:
        return Vector((230.0 + 6.0 * CABIN_PARTS.index(part), row, 5.0))
    x = {"BaseStation": 0.0, "Bullwheel": 0.0, "TopStation": 45.0, "MidStation": 90.0,
         "TowerHead_Support": 200.0, "TowerHead_Compression": 210.0}[part]
    return Vector((x, row, 12.0 if part in TOWER_PARTS else 0.0))


def all_parts():
    return [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]


def build_all():
    mb.write_palette()
    mb.palette_material()
    col = _collection(COLLECTION)
    _clear(col)
    for kind, part in all_parts():
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = _layout(kind, part)
        for lod in (0, 1):
            bm, tags = _part_mesh(kind, part, lod)
            obj = finish(name_of(kind, part, lod), bm, tags, root, col)
            obj.hide_set(lod != 0)
            obj.hide_render = lod != 0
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
    return [o.name for o in col.objects if o.type == "EMPTY" and o.parent is None]


# --- report ---------------------------------------------------------------------------------------------------------


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def _tris(kind, part, lod):
    return mb.triangles(_mesh(kind, part, lod))


def _verts(obj, swatch=None):
    uv = obj.data.uv_layers.active.data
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
    pts = [p for p in _verts(obj, k.RAIL) if abs(abs(p.y) - abs(y)) < 0.01 and abs(p.z - k.RAIL_Z) < 0.2 and (p.y > 0) == (y > 0)]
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
            "platform_top": max(p.z for p in _verts(obj, k.PLATFORM_TOP) if abs(p.x) > 0.5 or part == "MidStation"),
            "swatches": _swatches(obj),
            "rail_z": max(p.z for p in _verts(obj, k.RAIL)) - 0.11,
        }
    return out


def _swatches(obj):
    uv = obj.data.uv_layers.active.data
    found = set()
    by_uv = {mb.swatch_uv(s): s for s in mb.SWATCHES}
    for poly in obj.data.polygons:
        u = uv[poly.loop_indices[0]].uv
        for key, s in by_uv.items():
            if abs(u[0] - key[0]) < 1e-4 and abs(u[1] - key[1]) < 1e-4:
                found.add(s)
    names = {m.name for m in obj.data.materials}
    return found | names


STATION_PART_SWATCHES = {
    # Parts named in specs/gondola-models, by the swatch or material that only they use in that station.
    "BaseStation": {"hall glazing": k.WINDOW_MATERIAL, "hall roof": tk.ROOF_MATERIAL, "rail": k.RAIL, "conveyor tyres": k.TYRE,
                    "drive motor": "motor-green", "machine room windows": "glass", "operator cabin": "timber-light",
                    "platform": k.PLATFORM_TOP, "entrance sign": "rental-blue", "exit sign": "lime"},
    "TopStation": {"hall glazing": k.WINDOW_MATERIAL, "hall roof": tk.ROOF_MATERIAL, "rail": k.RAIL, "conveyor tyres": k.TYRE,
                   "tensioning carriage": "lift-yellow", "operator cabin": "timber-light", "platform": k.PLATFORM_TOP,
                   "exit sign": "lime"},
    "MidStation": {"hall glazing": k.WINDOW_MATERIAL, "hall roof": tk.ROOF_MATERIAL, "rails": k.RAIL, "conveyor tyres": k.TYRE,
                   "line sheaves": "rubber", "operator cabin": "timber-light", "platforms": k.PLATFORM_TOP},
}


def _shared_tris(make, lod):
    bm, _ = make(lod)
    n = sum(len(f.verts) - 2 for f in bm.faces)
    bm.free()
    return n


def tower_tris(kind, height, lod=0, head="Support"):
    """Foundation (fixed-grip kit) + (height - 2) wide mast segments (detachable kit) + this type's head."""
    import chair_kit as ck
    import detach_kit as dk
    return (_shared_tris(ck.tower_foundation, lod) + (height - k.HEAD_OFFSET) * _shared_tris(dk.tower_mast_segment_l, lod)
            + _tris(kind, f"TowerHead_{head}", lod))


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
            t = tower_tris(kind, height, 0, head)
            check(t <= TOWER_CAP, f"{height} m tower ({head.lower()}): LOD0 {t} <= {TOWER_CAP} (LOD1 {tower_tris(kind, height, 1, head)})")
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
        ceiling = min(p.z for p in _slot_verts(obj, tk.ROOF_MATERIAL))
        check(2.2 <= ceiling - floor <= 2.5, f"{part}: {ceiling - floor:.2f} m from the floor to the roof at the door (2.2-2.5)")
        t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
        check(t0 <= CABIN_CAP, f"{part}: LOD0 {t0} <= {CABIN_CAP}")
        check(t1 <= LOD1_SHARE * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
        slots = [m.name for m in obj.data.materials]
        check(k.BODY_MATERIAL in slots and k.WINDOW_MATERIAL in slots and tk.ROOF_MATERIAL in slots,
              f"{part}: submeshes {slots} (body for the colour, windows, roof)")
        points = [o for o in bpy.data.objects[name_of(kind, part)].children if "SitPoint" in o.name]
        per_bench = {}
        for o in points:
            per_bench[o.location.y > 0] = per_bench.get(o.location.y > 0, 0) + 1
        check(len(points) == spec["seats"] and set(per_bench.values()) == {spec["seats"] // 2},
              f"{part}: {len(points)} sitting points, {sorted(per_bench.values())} per bench")
    # Door opening: between the leaves' inner edges with the doors open, the frame free of the cabin wall.
    hw = spec["width"] / 2
    leaves = [p for p in _slot_verts(_mesh(kind, "Cabin_DoorsOpen", 0), k.BODY_MATERIAL) if p.x > hw + 0.02]
    inner = min(p.y for p in leaves if p.y > 0) - max(p.y for p in leaves if p.y < 0)
    check(inner >= 0.9, f"doors open: {inner:.2f} m clear opening (>= 0.9)")
    closed = [p for p in _slot_verts(_mesh(kind, "Cabin_DoorsClosed", 0), k.BODY_MATERIAL) if hw < p.x < hw + 0.05]
    check(closed and min(p.y for p in closed) <= -k.DOOR_HALF + 1e-3 and max(p.y for p in closed) >= k.DOOR_HALF - 1e-3,
          "doors closed: the leaves fill the opening")


def report(path=os.path.join(HERE, "report.txt")):
    lines = ["Gondola kit report (game-play-gondola-lift 3.1-3.2)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  FAIL ") + text)

    for part in SHARED_PARTS:
        t0, t1 = _tris(None, part, 0), _tris(None, part, 1)
        check(t1 <= LOD1_SHARE * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
    floor = k.CABLE_HEIGHT - k.GRIP_TO_FLOOR
    for kind, spec in k.TYPES.items():
        lines.append(f"{kind} (gauge {spec['gauge']} m, {spec['seats']} seats)")
        m = station_measurements(kind)
        r = m["r"]
        check(abs(m["bullwheel_diameter"] - spec["gauge"]) <= 0.01, f"bullwheel diameter {m['bullwheel_diameter']:.3f} m = gauge")
        for part in ("BaseStation", "TopStation", "MidStation"):
            pm = m[part]
            for y, sides in pm["rail"].items():
                check(all(abs(sides[s] - s * r) <= 0.01 for s in (1, -1)),
                      f"{part}: rail at y = {y:+.0f} m on x = {sides[1]:+.3f} / {sides[-1]:+.3f} (cable line +-{r:.2f})")
            check(abs(pm["rail_z"] - k.RAIL_Z) < 0.02, f"{part}: rail level at {pm['rail_z']:.2f} m (cable {k.CABLE_HEIGHT} m + 0.45)")
            check(abs(pm["platform_top"] - floor) <= 0.05,
                  f"{part}: platform top {pm['platform_top']:.3f} m, cabin floor {floor:.3f} m (grip {k.CABLE_HEIGHT} - {k.GRIP_TO_FLOOR}), "
                  f"difference {abs(pm['platform_top'] - floor):.3f} <= 0.05")
            missing = [n for n, s in STATION_PART_SWATCHES[part].items() if s not in pm["swatches"]]
            check(not missing, f"{part}: parts {', '.join(STATION_PART_SWATCHES[part])}" + (f" MISSING {missing}" if missing else ""))
        has_wheel_mid = "galvanised" in m["MidStation"]["swatches"] and any(abs(p.z - k.CABLE_HEIGHT) < 0.2 for p in _verts(_mesh(kind, "MidStation", 0), "galvanised"))
        check(not has_wheel_mid, "MidStation: no bullwheel")
        slots = [o for o in bpy.data.objects[name_of(kind, "BaseStation")].children if "ParkingSlot" in o.name]
        check(len(slots) == 8, f"BaseStation: {len(slots)} parking slots on the parking rail")
        wheel = _tris(kind, "Bullwheel", 0)
        for part in ("BaseStation", "TopStation", "MidStation", "Bullwheel"):
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            if part in ("BaseStation", "TopStation"):
                check(t0 + wheel <= STATION_CAP, f"{part}: LOD0 {t0} + wheel {wheel} = {t0 + wheel} <= {STATION_CAP}")
            elif part == "MidStation":
                check(t0 <= MID_CAP, f"{part}: LOD0 {t0} <= {MID_CAP}")
            else:
                lines.append(f"  --   {part}: LOD0 {t0}")
            check(t1 <= LOD1_SHARE * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
        cabin_and_tower_checks(kind, spec, check, lines)
    materials =sorted({m.name for o in bpy.data.collections[COLLECTION].objects if o.type == "MESH" for m in o.data.materials})
    allowed = {"MogulPalette", tk.ROOF_MATERIAL, k.WINDOW_MATERIAL, k.BODY_MATERIAL}
    check(set(materials) <= allowed, f"materials {materials} (MogulCabinBody imports as MogulPalette)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME CHECKS FAILED")
    text = "\n".join(lines)
    with open(path, "w", encoding="utf-8") as f:
        f.write(text + "\n")
    return text


# --- review ---------------------------------------------------------------------------------------------------------


def show_lod(lod):
    for o in bpy.data.collections[COLLECTION].objects:
        if o.type == "MESH":
            hidden = not o.name.endswith(f"_LOD{lod}")
            o.hide_set(hidden)
            o.hide_render = hidden


def _instance(src, col, location, name, rotation_z=0.0):
    obj = bpy.data.objects.new(name, src.data)
    col.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (0.0, 0.0, rotation_z)
    return obj


def _cable(col, name, p0, p1, radius=0.03):
    """A thin dark cable stand-in between two points, for the renders."""
    import bmesh
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    tags = {}
    tk.beam(bm, tags, p0, p1, radius * 2, "rubber")
    bm.to_mesh(me)
    bm.free()
    mat = bpy.data.materials.get("ReviewCable") or bpy.data.materials.new("ReviewCable")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.02, 0.02, 0.02, 1)
    me.materials.append(mat)
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    return obj


def review_stage():
    import build_chair as bc
    bc.review_stage()
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        try:
            scene.render.engine = "BLENDER_EEVEE_NEXT"
        except TypeError:
            pass


def render(path, eye, target, lens=35.0, resolution=(1440, 810)):
    import build_chair as bc
    return bc.render(path, eye, target, lens, resolution)


def _view(distance, pitch_deg, target, yaw_deg=200.0):
    p, y = math.radians(pitch_deg), math.radians(yaw_deg)
    return Vector(target) + Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))) * distance


def _hide_others(hidden):
    for c in bpy.data.collections:
        if c.name in (COLLECTION, REVIEW):
            continue
        c.hide_render = hidden
        for o in c.objects:
            o.hide_set(hidden)


def _review_extras(col):
    """Bullwheels in the top stations, cables out of every station along the line, and a detachable Six terminal for
    the "told apart" view."""
    for kind, spec in k.TYPES.items():
        r = spec["gauge"] / 2
        top = bpy.data.objects[name_of(kind, "TopStation")]
        _instance(_mesh(kind, "Bullwheel", 0), col, top.location, f"GReview_{kind}_TopWheel")
        base = bpy.data.objects[name_of(kind, "BaseStation")].location
        mid = bpy.data.objects[name_of(kind, "MidStation")].location
        for s in (1, -1):
            _cable(col, f"GReview_{kind}_BaseCable{s}", base + Vector((s * r, 0, k.CABLE_HEIGHT)), base + Vector((s * r, 38, k.CABLE_HEIGHT + 3)))
            _cable(col, f"GReview_{kind}_TopCable{s}", top.location + Vector((s * r, 0, k.CABLE_HEIGHT)), top.location + Vector((s * r, -38, k.CABLE_HEIGHT + 3)))
            _cable(col, f"GReview_{kind}_MidCable{s}", mid + Vector((s * r, -40, k.CABLE_HEIGHT + 3)), mid + Vector((s * r, 40, k.CABLE_HEIGHT + 3)))
            # Through the mid-station the cable runs level at the cable height.
            _cable(col, f"GReview_{kind}_MidCableIn{s}", mid + Vector((s * r, -k.MID_HALF, k.CABLE_HEIGHT)), mid + Vector((s * r, k.MID_HALF, k.CABLE_HEIGHT)))
    try:
        import detach_kit as dk
        bm, tags = dk.base_terminal(dk.TYPES["Six"]["gauge"], 0)
        finish("GReview_DetachableSixBase", bm, tags, None, col).location = (140.0, -ROW, 0.0)
        bm, tags = dk.bullwheel(dk.TYPES["Six"]["gauge"], 0)
        finish("GReview_DetachableSixWheel", bm, tags, None, col).location = (140.0, -ROW, 0.0)
    except Exception as e:  # the comparison is optional
        print("detachable comparison skipped:", e)


def render_reviews(folder=HERE):
    review_stage()
    col = _collection(REVIEW)
    _clear(col)
    _hide_others(True)
    show_lod(0)
    _review_extras(col)
    out = []
    for kind in k.TYPES:
        row = -ROW * list(k.TYPES).index(kind)
        low = kind.lower()
        out.append(render(os.path.join(folder, f"{low}_base_close.png"), (30, row + 48, 20), (0, row + 2, 3), lens=28))
        out.append(render(os.path.join(folder, f"{low}_top_close.png"), (75, row - 52, 20), (45, row - 4, 3), lens=28))
        out.append(render(os.path.join(folder, f"{low}_mid_close.png"), (128, row - 40, 22), (90, row, 3), lens=28))
    row = -ROW
    # Inside views through the open ends: the rail meeting the cable, tyres, the wheel and the platforms.
    out.append(render(os.path.join(folder, "ten_base_inside.png"), (9, row + 40, 6.0), (0, row + 2, 3.5), lens=26))
    out.append(render(os.path.join(folder, "ten_mid_inside.png"), (97, row - 42, 6.0), (90, row, 3.5), lens=26))
    out.append(render(os.path.join(folder, "ten_base_rail_side.png"), (16, row + 26, 5.0), (3.5, row + 26, 4.6), lens=30))
    for d in (150, 350):
        target = (70, -ROW / 2 - 25, 2)
        out.append(render(os.path.join(folder, f"stations_game_camera_{d}m.png"), _view(d, 42, target), target, lens=30))
    out.extend(render_towers_and_cabins(folder))
    show_lod(1)
    out.append(render(os.path.join(folder, "stations_lod1.png"), _view(200, 42, (70, -ROW / 2 - 25, 2)), (70, -ROW / 2 - 25, 2), lens=30))
    show_lod(0)
    _hide_others(False)
    return out


# --- export ---------------------------------------------------------------------------------------------------------


def export_all():
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, part in all_parts():
        root = bpy.data.objects[name_of(kind, part)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(root.name, EXPORT_FOLDER))
        finally:
            root.location = saved
    show_lod(0)
    return paths


def save(path=os.path.join(HERE, "gondola_lifts.blend")):
    review = bpy.data.collections.get(REVIEW)
    if review is not None:
        _clear(review)
    bpy.ops.wm.save_as_mainfile(filepath=path)
    return path


def main(argv):
    steps = set(argv) or {"build", "report"}
    build_all()
    if "report" in steps:
        print(report())
    if "export" in steps:
        for p in export_all():
            print("EXPORTED", p)
    if "render" in steps:
        for p in render_reviews():
            print("RENDERED", p)
    if "save" in steps:
        print("SAVED", save())




def _sit_markers(col, kind, part, at):
    import bmesh
    root = bpy.data.objects[name_of(kind, part)]
    mat = bpy.data.materials.get("ReviewMarker") or bpy.data.materials.new("ReviewMarker")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.9, 0.05, 0.05, 1)
    for e in root.children:
        if "SitPoint" not in e.name:
            continue
        me = bpy.data.meshes.new(f"Marker_{e.name}")
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.12)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat)
        obj = bpy.data.objects.new(f"Marker_{e.name}_{at.x:.0f}", me)
        col.objects.link(obj)
        obj.location = at + e.location + Vector((0, 0, 0.12))


def _recoloured(kind, part, colour, col, location, name):
    """A copy of a cabin with its BODY faces on another cabin colour swatch (what the view's palette offset does)."""
    src = _mesh(kind, part, 0)
    me = src.data.copy()
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    obj.location = location
    slot = [m.name for m in me.materials].index(k.BODY_MATERIAL)
    mb.paint(obj, colour, faces={p.index for p in me.polygons if p.material_index == slot})
    return obj


TOWER_SITE = Vector((0.0, 120.0, 0.0))


def towers_and_cabins_review(col):
    """Towers of 8 and 40 m (support and compression heads) with the cable and a cabin passing under each head;
    both cabins in both door poses with their sitting points; one cabin in each of the six colours."""
    import chair_kit as ck
    import detach_kit as dk
    kind, spec = "Ten", k.TYPES["Ten"]
    r = spec["gauge"] / 2
    found = finish("GReview_Foundation", *ck.tower_foundation(0), None, col)
    mast = finish("GReview_Mast", *dk.tower_mast_segment_l(0), None, col)
    found.hide_render = mast.hide_render = True
    for i, (height, head) in enumerate(((8, "Support"), (40, "Support"), (8, "Compression"), (40, "Compression"))):
        base = TOWER_SITE + Vector((0.0, 30.0 * i, 0.0))
        _instance(found, col, base, f"GT{i}_F")
        for s in range(height - k.HEAD_OFFSET):
            _instance(mast, col, base + Vector((0, 0, s)), f"GT{i}_S{s}")
        _instance(_mesh(kind, f"TowerHead_{head}", 0), col, base + Vector((0, 0, height)), f"GT{i}_H")
        for side in (1, -1):
            _cable(col, f"GT{i}_C{side}", base + Vector((side * r, -14, height + (0.6 if head == "Support" else -0.6))),
                   base + Vector((side * r, 0, height)))
            _cable(col, f"GT{i}_D{side}", base + Vector((side * r, 0, height)),
                   base + Vector((side * r, 14, height + (0.6 if head == "Support" else -0.6))))
        _instance(_mesh(kind, "Cabin_DoorsClosed", 0), col, base + Vector((r, 4.0, height)), f"GT{i}_Cabin")
        _instance(_mesh(kind, "Cabin_DoorsClosed", 0), col, base + Vector((-r, -4.0, height)), f"GT{i}_CabinDown", math.pi)
    for j, kind2 in enumerate(k.TYPES):
        for p, part in enumerate(CABIN_PARTS):
            at = Vector((60.0 + 7.0 * p, 120.0 + 10.0 * j, 5.0))
            _instance(_mesh(kind2, part, 0), col, at, f"GC_{kind2}_{part}")
            _sit_markers(col, kind2, part, at)
    for c, colour in enumerate(k.CABIN_COLOURS):
        _recoloured("Eight", "Cabin_DoorsClosed", colour, col, Vector((60.0 + 4.0 * c, 160.0, 5.0)), f"GColour_{c}")


def render_towers_and_cabins(folder=HERE):
    col = bpy.data.collections[REVIEW]
    towers_and_cabins_review(col)
    out = []
    out.append(render(os.path.join(folder, "towers_8m_40m.png"), (-75, 150, 30), (0, 165, 20), lens=30))
    out.append(render(os.path.join(folder, "tower_40m_head_cabins.png"), (-12, 140, 46), (0, 150, 40), lens=35))
    out.append(render(os.path.join(folder, "tower_compression_head.png"), (-10, 196, 6), (0, 210, 8), lens=35))
    out.append(render(os.path.join(folder, "cabins_doors_closed_open.png"), (78, 108, 7.5), (64, 125, 2.5), lens=40))
    out.append(render(os.path.join(folder, "cabins_six_colours.png"), (70, 138, 9.0), (70, 160, 2.5), lens=40))
    return out


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
