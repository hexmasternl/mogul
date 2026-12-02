"""Builds, reports, assembles and exports the tow lift kits (assets-tow-lifts tasks 4.1-4.5).

Run inside Blender (the MCP server) with art/blender and art/blender/lifts/tow on sys.path:
    import build_tow as bt; bt.build_all(); print(bt.report())
    bt.assemble_all(); bt.render_reviews()       # 300 m Button and 900 m T-bar on a 15 deg slope
    bt.export_all()                              # FBX per part into Content/Models/Lifts/Tow
Every part is an empty TowLift_{Type}_{Part} with children TowLift_{Type}_{Part}_LOD0 and _LOD1.
"""
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

import mogul_blender as mb
import tow_kit as k

HERE = os.path.dirname(os.path.abspath(__file__))
COLLECTION = "TowLifts"
ASSEMBLY = "Assembly"
EXPORT_FOLDER = os.path.join("Lifts", "Tow")

STATIONS = ("BaseStation", "TopStation")
WHEEL = ("Bullwheel",)
POLE = ("PoleFoundation", "PoleMast", "PoleHead")
CARRIER_PIECES = ("CarrierHead", "CarrierRod", "CarrierEnd")
CARRIERS = ("CarrierEmpty", "CarrierRidden")
PARTS = STATIONS + WHEEL + POLE + CARRIER_PIECES + CARRIERS

# Design §6 authoring targets (spec caps in brackets): station 4,000 [4,000], pole 500 [600], carrier 120 [150].
BUDGET = {"station": 4000, "pole": 500, "carrier": 120}


def name_of(kind, part, lod=None):
    return f"TowLift_{kind}_{part}" + ("" if lod is None else f"_LOD{lod}")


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


def _part_mesh(kind, part, lod):
    spec = k.TYPES[kind]
    g, c = spec["gauge"], spec["colour"]
    if part == "BaseStation":
        return k.base_station(g, c, lod)
    if part == "TopStation":
        return k.top_station(g, c, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, c, lod)
    if part == "PoleFoundation":
        return k.pole_foundation(lod)
    if part == "PoleMast":
        return k.pole_mast(c, lod)
    if part == "PoleHead":
        return k.pole_head(g, c, lod)
    if part == "CarrierHead":
        return k.carrier_head(kind, c, lod)
    if part == "CarrierRod":
        return k.carrier_rod(kind, lod)
    if part == "CarrierEnd":
        return k.carrier_end(kind, c, lod)
    return k.carrier_pose(kind, c, part == "CarrierRidden", lod)


def _layout(kind, part):
    """Review layout: one row per type, parts side by side (x), types 30 m apart (y); the bullwheel sits on the
    base station it turns in."""
    row = list(k.TYPES).index(kind)
    x = {"BaseStation": 0, "TopStation": 12, "Bullwheel": 0, "PoleFoundation": 22, "PoleMast": 22, "PoleHead": 22,
         "CarrierHead": 28, "CarrierRod": 29, "CarrierEnd": 30, "CarrierEmpty": 32, "CarrierRidden": 34}[part]
    z = {"PoleHead": 6.0, "CarrierHead": 7.0, "CarrierRod": 7.0, "CarrierEnd": 7.0, "CarrierEmpty": 7.0, "CarrierRidden": 7.0}.get(part, 0.0)
    return Vector((x, -30.0 * row, z))


def build_all():
    """Every part of both kits, LOD0 and LOD1, laid out for review in the TowLifts collection."""
    mb.palette_material()
    col = _collection(COLLECTION)
    _clear(col)
    for kind in k.TYPES:
        for part in PARTS:
            root = bpy.data.objects.new(name_of(kind, part), None)
            col.objects.link(root)
            root.location = _layout(kind, part)
            for lod in (0, 1):
                bm, tags = _part_mesh(kind, part, lod)
                obj = k.finish(name_of(kind, part, lod), bm, tags, root, col)
                obj.hide_set(lod != 0)
                obj.hide_render = lod != 0
            if part == "PoleMast":
                root.scale = (1, 1, 5.0)   # review only: a 6 m pole (mast 5 m + head drop 1 m)
    return [o.name for o in col.objects if o.type == "EMPTY"]


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def _tris(kind, part, lod):
    return mb.triangles(_mesh(kind, part, lod))


def _verts(obj, swatch):
    """Local vertex positions of the faces painted with `swatch`."""
    u, v = mb.swatch_uv(swatch)
    uv = obj.data.uv_layers.active.data
    out = []
    for poly in obj.data.polygons:
        l0 = poly.loop_indices[0]
        if abs(uv[l0].uv[0] - u) < 1e-4 and abs(uv[l0].uv[1] - v) < 1e-4 and poly.material_index == 0:
            out.extend(Vector(obj.data.vertices[i].co) for i in poly.vertices)
    return out


def measurements(kind):
    """Measured sizes for the report (spec 'Real scale')."""
    g = k.TYPES[kind]["gauge"]
    st = _mesh(kind, "Bullwheel", 0)
    rim = [p for p in _verts(st, "galvanised") if abs(p.z - k.WHEEL_HEIGHT) < 0.2 and math.hypot(p.x, p.y) < g]
    radii = sorted(math.hypot(p.x, p.y) for p in rim)
    groove = (radii[0] + radii[-1]) / 2 if radii else 0
    head = _mesh(kind, "PoleHead", 0)
    sheaves = [p for p in _verts(head, "rubber")]
    right = [p.x for p in sheaves if p.x > 0]
    left = [p.x for p in sheaves if p.x < 0]
    sheave_top = max(p.z for p in sheaves) if sheaves else 0
    end = _mesh(kind, "CarrierEnd", 0)
    width = end.dimensions.x
    ridden = _mesh(kind, "CarrierRidden", 0)
    low = min(v.co.z for v in ridden.data.vertices)
    riding = -(low + (0.025 if kind == "Button" else 0.1))  # disc centre / bar under the pads
    return {
        "gauge": g,
        "rim inner-outer": (round(radii[0] * 2, 3), round(radii[-1] * 2, 3)) if radii else None,
        "groove diameter": round(2 * (radii[-1] - 0.06), 3) if radii else None,
        "sheaves at x": (round(sum(left) / len(left), 3), round(sum(right) / len(right), 3)) if right and left else None,
        "sheave tops z": round(sheave_top, 3),
        "disc/bar width": round(width, 3),
        "ridden end above ground (6 m cable)": round(k.CABLE_CLEARANCE_REF - riding, 3),
    }


def report():
    lines = []
    ok = True
    for kind in k.TYPES:
        lines.append(f"== {kind} (gauge {k.TYPES[kind]['gauge']} m, frames {k.TYPES[kind]['colour']}) ==")
        for key, value in measurements(kind).items():
            lines.append(f"  {key:38s} {value}")
        for part in PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            dims = tuple(round(d, 2) for d in _mesh(kind, part, 0).dimensions)
            lines.append(f"  {part:16s} LOD0 {t0:5d}  LOD1 {t1:4d}  ({t1 / t0:4.0%})  {dims} m")
        groups = {"station": [(p, "Bullwheel") for p in STATIONS], "pole": [POLE], "carrier": [(p,) for p in CARRIERS]}
        for group, sets in groups.items():
            for parts in sets:
                t0 = sum(_tris(kind, p, 0) for p in parts)
                t1 = sum(_tris(kind, p, 1) for p in parts)
                good = t0 <= BUDGET[group] and t1 <= 0.3 * t0
                ok &= good
                lines.append(f"  check {group:8s} {'+'.join(parts):40s} LOD0 {t0:5d} <= {BUDGET[group]:5d}, "
                             f"LOD1 {t1:4d} <= 30% ({t1 / t0:.0%})  {'ok' if good else 'OVER'}")
    lines.append(longest_tbar())
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def longest_tbar():
    """Design §6 worst case: 1,500 m T-bar, 2 stations, 57 poles, 150 carriers, ~2,000 cable triangles."""
    st = _tris("TBar", "BaseStation", 0) + _tris("TBar", "TopStation", 0)
    pole = sum(_tris("TBar", p, 0) for p in POLE)
    carrier = max(_tris("TBar", "CarrierEmpty", 0), _tris("TBar", "CarrierRidden", 0))
    total = st + 57 * pole + 150 * carrier + 2000
    return f"  longest T-bar at full detail: {st} + 57 x {pole} + 150 x {carrier} + 2000 = {total} (spec <= 60,000)"


def show_lod(lod):
    for o in bpy.data.collections[COLLECTION].objects:
        if o.type == "MESH":
            hidden = not o.name.endswith(f"_LOD{lod}")
            o.hide_set(hidden)
            o.hide_render = hidden


# --- assembly on a sample slope (task 4.4) ----------------------------------------------------------------------


def _instance(src_name, col, matrix, name):
    src = bpy.data.objects[src_name]
    obj = bpy.data.objects.new(name, src.data)
    col.objects.link(obj)
    obj.matrix_world = matrix
    return obj


def _cable(col, name, points):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = 0.03
    curve.bevel_resolution = 1
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for p, q in zip(spline.points, points):
        p.co = (q.x, q.y, q.z, 1.0)
    spline.use_cyclic_u = True
    obj = bpy.data.objects.new(name, curve)
    col.objects.link(obj)
    mat = bpy.data.materials.get("ReviewCable") or bpy.data.materials.new("ReviewCable")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.02, 0.02, 0.02, 1)
    curve.materials.append(mat)
    return obj


def assemble(kind, length, slope_deg, origin, col, ridden_every=3):
    """A straight line up an even slope: stations, poles every ~30 m at 6 m, the cable loop and the carriers."""
    g = k.TYPES[kind]["gauge"]
    r = g / 2
    t = math.tan(math.radians(slope_deg))
    lh = length * math.cos(math.radians(slope_deg))
    o = Vector(origin)

    def ground(y):
        return o.z + y * t

    def at(x, y, z):
        return Vector((o.x + x, o.y + y, z))

    _instance(name_of(kind, "BaseStation", 0), col, Matrix.Translation(at(0, 0, ground(0))), f"{kind}_Base")
    _instance(name_of(kind, "TopStation", 0), col, Matrix.Translation(at(0, lh, ground(lh))), f"{kind}_Top")
    _instance(name_of(kind, "Bullwheel", 0), col, Matrix.Translation(at(0, 0, ground(0))), f"{kind}_BaseWheel")
    _instance(name_of(kind, "Bullwheel", 0), col, Matrix.Translation(at(0, lh, ground(lh))), f"{kind}_TopWheel")
    spans = max(1, round(length / 30.0))
    supports = [(0.0, ground(0) + k.WHEEL_HEIGHT)]
    for i in range(1, spans):
        y = lh * i / spans
        h = 6.0
        base = at(0, y, ground(y))
        _instance(name_of(kind, "PoleFoundation", 0), col, Matrix.Translation(base), f"{kind}_Foundation_{i}")
        _instance(name_of(kind, "PoleMast", 0), col, Matrix.Translation(base) @ Matrix.Diagonal((1, 1, h - k.HEAD_DROP, 1)),
                  f"{kind}_Mast_{i}")
        _instance(name_of(kind, "PoleHead", 0), col, Matrix.Translation(base + Vector((0, 0, h))), f"{kind}_Head_{i}")
        supports.append((y, ground(y) + h))
    supports.append((lh, ground(lh) + k.WHEEL_HEIGHT))

    def cable_z(y):
        for (ya, za), (yb, zb) in zip(supports, supports[1:]):
            if y <= yb:
                s = (y - ya) / max(yb - ya, 1e-6)
                return za + (zb - za) * s - 0.01 * 4 * (yb - ya) * s * (1 - s)
        return supports[-1][1]

    pts = [at(r, y, cable_z(y)) for y in [lh * i / 400 for i in range(401)]]
    pts += [at(r * math.cos(a), lh + r * math.sin(a), cable_z(lh)) for a in [math.pi * i / 16 for i in range(1, 16)]]
    pts += [at(-r, y, cable_z(y)) for y in [lh * (400 - i) / 400 for i in range(401)]]
    pts += [at(r * math.cos(a), r * math.sin(a), cable_z(0)) for a in [math.pi + math.pi * i / 16 for i in range(1, 16)]]
    _cable(col, f"{kind}_Cable", pts)

    spacing = 14.0 if kind == "Button" else 20.0
    n = int(2 * lh // spacing)
    for i in range(n):
        s = (i + 0.5) * (2 * lh / n)
        up = s < lh
        y = s if up else 2 * lh - s
        x = r if up else -r
        ridden = up and i % ridden_every == 0
        part = "CarrierRidden" if ridden else "CarrierEmpty"
        clamp = at(x, y, cable_z(y))
        m = Matrix.Translation(clamp)
        if ridden:
            # Rod stretched to the ground clearance: rebuild from pieces with the right length.
            clearance = clamp.z - ground(y)
            rod = clearance - k.RIDER_HEIGHT - k.SPRING_BOX_BOTTOM + k.end_drop(kind) * -1 + 0.0
            _instance(name_of(kind, "CarrierHead", 0), col, m, f"{kind}_CarrierHead_{i}")
            _instance(name_of(kind, "CarrierRod", 0), col,
                      m @ Matrix.Translation((0, 0, -k.SPRING_BOX_BOTTOM)) @ Matrix.Diagonal((1, 1, rod, 1)), f"{kind}_CarrierRod_{i}")
            _instance(name_of(kind, "CarrierEnd", 0), col,
                      m @ Matrix.Translation((0, 0, -k.SPRING_BOX_BOTTOM - rod)), f"{kind}_CarrierEnd_{i}")
        else:
            _instance(name_of(kind, part, 0), col, m, f"{kind}_Carrier_{i}")
    return lh, lh * t


def assemble_all(slope_deg=15.0):
    """300 m Button and 900 m T-bar side by side on one 15 deg slope, 60 m apart (task 4.4)."""
    col = _collection(ASSEMBLY)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.curves):
        if c.users == 0:
            bpy.data.curves.remove(c)
    origin_button = (-40.0, 0.0, 0.0)
    origin_tbar = (20.0, 0.0, 0.0)
    assemble("Button", 300.0, slope_deg, origin_button, col)
    assemble("TBar", 900.0, slope_deg, origin_tbar, col)
    slope = bpy.data.objects.get("ReviewSlope")
    if slope is None:
        t = math.tan(math.radians(slope_deg))
        me = bpy.data.meshes.new("ReviewSlope")
        me.from_pydata([(-300, -300, -300 * t - 0.02), (300, -300, -300 * t - 0.02), (300, 1200, 1200 * t - 0.02),
                        (-300, 1200, 1200 * t - 0.02)], [], [(0, 1, 2, 3)])
        slope = bpy.data.objects.new("ReviewSlope", me)
        col.objects.link(slope)
        mat = bpy.data.materials.new("ReviewSnow")
        mat.use_nodes = True
        next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.86, 0.9, 0.95, 1)
        me.materials.append(mat)
    return [o.name for o in col.objects][:5]


def review_stage():
    scene = bpy.context.scene
    sun = bpy.data.objects.get("ReviewSun")
    if sun is None:
        sun = bpy.data.objects.new("ReviewSun", bpy.data.lights.new("ReviewSun", "SUN"))
        scene.collection.objects.link(sun)
    sun.data.energy = 4.0
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    world = scene.world or bpy.data.worlds.new("ReviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.55, 0.7, 0.9, 1.0)
    bg.inputs[1].default_value = 0.8
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        pass


def render(path, eye, target, lens=35.0, resolution=(1600, 900)):
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ReviewCamera")
    if cam is None:
        cam = bpy.data.objects.new("ReviewCamera", bpy.data.cameras.new("ReviewCamera"))
        scene.collection.objects.link(cam)
    cam.data.lens = lens
    cam.data.clip_end = 3000.0
    cam.location = eye
    cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def _view(distance, pitch_deg, target, yaw_deg=200.0):
    """Eye at `distance` from `target`, looking down `pitch_deg`, from compass direction `yaw_deg`."""
    p, y = math.radians(pitch_deg), math.radians(yaw_deg)
    offset = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))) * distance
    return tuple(Vector(target) + offset)


def render_reviews(folder=HERE):
    review_stage()
    bpy.context.scene.eevee.taa_render_samples = 32
    out = []
    kit = bpy.data.collections[COLLECTION]
    asm = bpy.data.collections.get(ASSEMBLY)

    # Kit sheet: every LOD0 part of both types.
    show_lod(0)
    if asm:
        asm.hide_render = True
    out.append(render(os.path.join(folder, "kit_lod0.png"), (17, -75, 26), (17, -15, 3), lens=40))
    show_lod(1)
    out.append(render(os.path.join(folder, "kit_lod1.png"), (17, -75, 26), (17, -15, 3), lens=40))
    show_lod(0)
    out.append(render(os.path.join(folder, "base_stations_side_by_side.png"), (6, -52, 14), (6, -15, 3), lens=45))
    out.append(render(os.path.join(folder, "button_base_close.png"), (9, 9, 7), (1, -1, 3.5), lens=30))
    out.append(render(os.path.join(folder, "tbar_top_close.png"), (-8, -30 + 9, 7.5), (0, -30 - 0.5, 3.5), lens=30))
    out.append(render(os.path.join(folder, "pole_heads_carriers_close.png"), (31, 6, 8), (28, -14, 5.5), lens=35))

    # Assembled lines on the slope.
    kit.hide_render = True
    if asm:
        asm.hide_render = False
        t = math.tan(math.radians(15))
        for d in (150, 350):
            target = (-10, 120, 120 * t)
            out.append(render(os.path.join(folder, f"lines_game_camera_{d}m.png"), _view(d, 40, target), target))
        target = (-40, 45, 45 * t + 2)
        out.append(render(os.path.join(folder, "button_line_close.png"), _view(40, 22, target, 230), target))
        target = (20, 2, 3)
        out.append(render(os.path.join(folder, "tbar_base_loading_close.png"), _view(22, 20, target, 210), target))
    kit.hide_render = False
    return out


# --- export (task 4.5) ------------------------------------------------------------------------------------------


def export_all():
    """One FBX per part and type into Content/Models/Lifts/Tow (root moved to the origin while exporting)."""
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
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
            try:
                paths.append(mb.export_fbx(root.name, EXPORT_FOLDER))
            finally:
                root.location, root.scale = saved_loc, saved_scale
    show_lod(0)
    return paths


def save(path=os.path.join(HERE, "tow_lifts.blend")):
    bpy.ops.wm.save_as_mainfile(filepath=path)
    return path
