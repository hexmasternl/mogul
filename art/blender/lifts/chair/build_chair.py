"""Builds, reports, assembles and exports the fixed-grip chairlift kit (assets-chair-lift-elements tasks 4.1-4.7).

Run inside Blender (the MCP server) with art/blender, art/blender/lifts/tow and art/blender/lifts/chair on sys.path:
    import build_chair as bc; bc.build_all(); print(bc.report())
    bc.render_reviews()        # kit close-ups, towers of 6 and 20 m, chairs, game-camera views
    bc.export_all(); bc.save()
Parts are empties ChairLift_{Type}_{Part} (or ChairLift_Tower_{Part} for the shared tower pieces) with children
..._LOD0 and ..._LOD1; chairs also carry SitPoint_1..n empties.
"""
import math
import os

import bpy
from mathutils import Vector

import chair_kit as k
import mogul_blender as mb
import tow_kit as tk

HERE = os.path.dirname(os.path.abspath(__file__))
COLLECTION = "ChairLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Chair")

TYPE_PARTS = ("BaseStation", "TopStation", "Bullwheel", "TowerHead_Support", "TowerHead_Compression", "Chair_BarUp", "Chair_BarDown")
SHARED_PARTS = ("Tower_Foundation", "Tower_MastSegment")

# Spec caps per part at LOD0 (design authoring targets in brackets): station 6,000 [5,500], 20 m tower 900 [850],
# chair 220 / 260 / 300 [200 / 240 / 280]. The station budget counts the bullwheel turning in it.
STATION_CAP = 5500
TOWER_CAP = 850
CHAIR_CAP = {"Double": 200, "Triple": 240, "Quad": 280}


def name_of(kind, part, lod=None):
    base = f"ChairLift_{part}" if kind is None else f"ChairLift_{kind}_{part}"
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


def _part_mesh(kind, part, lod):
    if kind is None:
        return k.tower_foundation(lod) if part == "Tower_Foundation" else k.tower_mast_segment(lod)
    spec = k.TYPES[kind]
    g = spec["gauge"]
    if part == "BaseStation":
        return k.base_station(g, lod)
    if part == "TopStation":
        return k.top_station(g, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, lod)
    if part.startswith("TowerHead"):
        return k.tower_head(g, part.endswith("Compression"), lod)
    return k.chair(spec["width"], spec["seats"], part.endswith("BarDown"), lod)


def _layout(kind, part):
    """Review layout: one row per type 40 m apart, parts side by side; the bullwheel sits in the base station."""
    if kind is None:
        return Vector(({"Tower_Foundation": -14.0, "Tower_MastSegment": -14.0}[part], 0.0, 0.0 if part == "Tower_Foundation" else 0.6))
    row = list(k.TYPES).index(kind)
    x = {"BaseStation": 0, "Bullwheel": 0, "TopStation": 22, "TowerHead_Support": 40, "TowerHead_Compression": 48,
         "Chair_BarUp": 56, "Chair_BarDown": 60}[part]
    z = {"TowerHead_Support": 8.0, "TowerHead_Compression": 8.0, "Chair_BarUp": 3.5, "Chair_BarDown": 3.5}.get(part, 0.0)
    return Vector((x, -40.0 * row, z))


def build_all():
    """Every part, LOD0 and LOD1, in the ChairLifts collection; writes the palette with the chairlift swatches."""
    mb.write_palette()
    mb.palette_material()
    col = _collection(COLLECTION)
    _clear(col)
    parts = [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]
    for kind, part in parts:
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = _layout(kind, part)
        for lod in (0, 1):
            bm, tags = _part_mesh(kind, part, lod)
            obj = tk.finish(name_of(kind, part, lod), bm, tags, root, col)
            obj.hide_set(lod != 0)
            obj.hide_render = lod != 0
        if part.startswith("Chair_"):
            spec = k.TYPES[kind]
            for i, p in enumerate(k.sitting_points(spec["width"], spec["seats"])):
                e = bpy.data.objects.new(f"{name_of(kind, part)}_SitPoint_{i + 1}", None)
                col.objects.link(e)
                e.parent = root
                e.location = p
                e.empty_display_size = 0.15
    return [o.name for o in col.objects if o.type == "EMPTY" and o.parent is None]


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def _tris(kind, part, lod):
    return mb.triangles(_mesh(kind, part, lod))


def tower_tris(kind, height, lod=0):
    segments = height - k.HEAD_OFFSET
    return (_tris(None, "Tower_Foundation", lod) + segments * _tris(None, "Tower_MastSegment", lod)
            + _tris(kind, "TowerHead_Support", lod))


def _verts(obj, swatch):
    u, v = mb.swatch_uv(swatch)
    uv = obj.data.uv_layers.active.data
    out = []
    for poly in obj.data.polygons:
        l0 = poly.loop_indices[0]
        if abs(uv[l0].uv[0] - u) < 1e-4 and abs(uv[l0].uv[1] - v) < 1e-4 and poly.material_index == 0:
            out.extend(Vector(obj.data.vertices[i].co) for i in poly.vertices)
    return out


def measurements(kind):
    spec = k.TYPES[kind]
    wheel = _mesh(kind, "Bullwheel", 0)
    rim = _verts(wheel, "galvanised")
    groove = max(math.hypot(p.x, p.y) for p in rim) - 0.05
    head = _mesh(kind, "TowerHead_Support", 0)
    sheaves = _verts(head, "rubber")
    sheave_x = sorted({round(abs(p.x - 0.0), 2) for p in sheaves})
    cushions = _verts(_mesh(kind, "Chair_BarUp", 0), k.CUSHION)
    seat_width = max(p.x for p in cushions) - min(p.x for p in cushions)
    seat_top = max(p.z for p in cushions if p.y > -0.27)
    loading = _verts(_mesh(kind, "BaseStation", 0), "rubber")
    floor = max(p.z for p in loading)
    return {
        "bullwheel_diameter": 2 * groove,
        "sheave_centre_x": (min(sheave_x) + max(sheave_x)) / 2,
        "seat_width": seat_width,
        "seat_above_loading": (k.CABLE_HEIGHT + seat_top) - floor,
        "grip_to_seat": -seat_top,
        "passing_gap": spec["gauge"] - seat_width,
        "sitting_points": len([o for o in bpy.data.objects[name_of(kind, "Chair_BarUp")].children if "SitPoint" in o.name]),
    }


def report(path=os.path.join(HERE, "report.txt")):
    lines = ["Chairlift kit report (assets-chair-lift-elements 4.1-4.5)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  FAIL ") + text)

    for part in SHARED_PARTS:
        t0, t1 = _tris(None, part, 0), _tris(None, part, 1)
        check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
    seat_ranges = {"Double": (1.1, 1.3), "Triple": (1.6, 1.9), "Quad": (2.1, 2.5)}
    for kind, spec in k.TYPES.items():
        lines.append(f"{kind} (gauge {spec['gauge']} m, {spec['seats']} seats)")
        m = measurements(kind)
        check(abs(m["bullwheel_diameter"] - spec["gauge"]) <= 0.01, f"bullwheel diameter {m['bullwheel_diameter']:.3f} m")
        check(abs(m["sheave_centre_x"] - spec["gauge"] / 2) <= 0.01, f"head sheaves at x = +-{m['sheave_centre_x']:.3f} m")
        lo, hi = seat_ranges[kind]
        check(lo <= m["seat_width"] <= hi, f"seat width {m['seat_width']:.2f} m (spec {lo}-{hi})")
        check(0.45 <= m["seat_above_loading"] <= 0.55, f"seat {m['seat_above_loading']:.3f} m above the loading area")
        check(abs(m["grip_to_seat"] - 2.7) < 1e-3, f"grip to seat {m['grip_to_seat']:.3f} m")
        check(m["passing_gap"] >= 1.5, f"passing chairs {m['passing_gap']:.2f} m apart")
        check(m["sitting_points"] == spec["seats"], f"{m['sitting_points']} sitting points")
        for part in TYPE_PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            cap = STATION_CAP if "Station" in part else CHAIR_CAP[kind] if part.startswith("Chair") else None
            if "Station" in part:
                t0w = t0 + _tris(kind, "Bullwheel", 0)
                check(t0w <= cap, f"{part}: LOD0 {t0} + wheel = {t0w} <= {cap}")
            elif cap:
                check(t0 <= cap, f"{part}: LOD0 {t0} <= {cap}")
            else:
                lines.append(f"  --   {part}: LOD0 {t0}")
            check(t1 <= 0.3 * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
        t20 = tower_tris(kind, 20)
        check(t20 <= TOWER_CAP, f"20 m tower {t20} <= {TOWER_CAP} (LOD1 {tower_tris(kind, 20, 1)})")
        stations = _tris(kind, "BaseStation", 0) + _tris(kind, "TopStation", 0) + 2 * _tris(kind, "Bullwheel", 0)
        lines.append(f"  --   stations together {stations}")
    materials = sorted({m.name for o in bpy.data.collections[COLLECTION].objects if o.type == "MESH" for m in o.data.materials})
    check(set(materials) <= {"MogulPalette", tk.ROOF_MATERIAL}, f"materials {materials}")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME CHECKS FAILED")
    text = "\n".join(lines)
    with open(path, "w", encoding="utf-8") as f:
        f.write(text + "\n")
    return text


# --- review --------------------------------------------------------------------------------------------------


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


def towers_review(col, origin, kind="Quad"):
    """A 6 m and a 20 m tower side by side, support and compression heads, for the review render."""
    out = []
    for i, (height, head) in enumerate(((6, "Support"), (20, "Support"), (12, "Compression"))):
        base = Vector(origin) + Vector((i * 9.0, 0.0, 0.0))
        out.append(_instance(_mesh(None, "Tower_Foundation", 0), col, base, f"T{i}_F"))
        for s in range(height - k.HEAD_OFFSET):
            out.append(_instance(_mesh(None, "Tower_MastSegment", 0), col, base + Vector((0, 0, s)), f"T{i}_S{s}"))
        out.append(_instance(_mesh(kind, f"TowerHead_{head}", 0), col, base + Vector((0, 0, height)), f"T{i}_H"))
    return out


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
    ground = bpy.data.objects.get("ReviewGround")
    if ground is None:
        me = bpy.data.meshes.new("ReviewGround")
        me.from_pydata([(-200, -300, -0.02), (300, -300, -0.02), (300, 200, -0.02), (-200, 200, -0.02)], [], [(0, 1, 2, 3)])
        ground = bpy.data.objects.new("ReviewGround", me)
        scene.collection.objects.link(ground)
        mat = bpy.data.materials.get("ReviewSnow") or bpy.data.materials.new("ReviewSnow")
        mat.use_nodes = True
        next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.9, 0.93, 0.97, 1)
        me.materials.append(mat)
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        pass
    scene.eevee.taa_render_samples = 32


def render(path, eye, target, lens=35.0, resolution=(1600, 900)):
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ReviewCamera")
    if cam is None:
        cam = bpy.data.objects.new("ReviewCamera", bpy.data.cameras.new("ReviewCamera"))
        scene.collection.objects.link(cam)
    cam.location = Vector(eye)
    cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    cam.data.clip_end = 2000
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def _view(distance, pitch_deg, target, yaw_deg=200.0):
    p, y = math.radians(pitch_deg), math.radians(yaw_deg)
    t = Vector(target)
    return t + Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))) * distance


def render_reviews(folder=HERE):
    review_stage()
    col = _collection("ChairReview")
    _clear(col)
    show_lod(0)
    towers_review(col, (-40.0, 0.0, 0.0))
    for kind in k.TYPES:
        top = bpy.data.objects[name_of(kind, "TopStation")]
        _instance(_mesh(kind, "Bullwheel", 0), col, top.location, f"Review_{kind}_TopWheel")
    # A T-bar base station next to the Quad base for the "told apart" check, if the tow kit is in this file.
    tbar = bpy.data.objects.get("TowLift_TBar_BaseStation_LOD0")
    if tbar is not None:
        _instance(tbar, col, (-14.0, -80.0, 0.0), "Review_TBarBase")
        wheel = bpy.data.objects.get("TowLift_TBar_Bullwheel_LOD0")
        if wheel is not None:
            _instance(wheel, col, (-14.0, -80.0, 0.0), "Review_TBarWheel")
    out = []
    out.append(render(os.path.join(folder, "kit_overview.png"), (30, -150, 45), (28, -40, 2), lens=40))
    for kind in k.TYPES:
        y = -40.0 * list(k.TYPES).index(kind)
        out.append(render(os.path.join(folder, f"{kind.lower()}_base_close.png"), (14, y + 16, 8), (1, y - 1, 2.5), lens=30))
        out.append(render(os.path.join(folder, f"{kind.lower()}_top_close.png"), (34, y - 18, 9), (22, y + 1, 3), lens=30))
    out.append(render(os.path.join(folder, "chairs_close.png"), (58, -100, 6), (58, -40, 1.5), lens=55))
    out.append(render(os.path.join(folder, "towers_6m_20m.png"), (-31, -34, 10), (-31, 0, 9), lens=35))
    out.append(render(os.path.join(folder, "quad_vs_tbar_base.png"), (-4, -118, 16), (-6, -80, 2), lens=35))
    for d in (150, 350):
        target = (30, -40, 2)
        out.append(render(os.path.join(folder, f"kit_game_camera_{d}m.png"), _view(d, 42, target), target, lens=30))
    show_lod(1)
    out.append(render(os.path.join(folder, "kit_lod1.png"), (30, -150, 45), (28, -40, 2), lens=40))
    show_lod(0)
    return out


# --- export (task 4.7) ----------------------------------------------------------------------------------------


def export_all():
    """One FBX per part into Content/Models/Lifts/Chair, the root moved to the origin while exporting."""
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    parts = [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]
    for kind, part in parts:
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


def save(path=os.path.join(HERE, "chair_lifts.blend")):
    bpy.ops.wm.save_as_mainfile(filepath=path)
    return path
