"""Builds, reports, assembles and exports the detachable chairlift kit (assets-detachable-chair-lift-models 4.1-4.7).

Run inside Blender (the MCP server) with art/blender, art/blender/lifts/tow, art/blender/lifts/chair and
art/blender/lifts/detachable on sys.path:
    import build_detachable as bd; bd.build_all(); print(bd.report())
    bd.render_reviews()        # terminals, towers of 6 and 25 m, chairs in every pose, game-camera views
    bd.export_all(); bd.save()
Parts are empties Detachable_{Type}_{Part} (Detachable_Tower_MastSegment_L for the shared mast piece) with children
..._LOD0 and ..._LOD1; chairs also carry SitPoint_1..n empties. Tower_Foundation is the fixed-grip kit's
(ChairLift_Tower_Foundation), reused as is.
"""
import math
import os

import bpy
from mathutils import Vector

import chair_kit as ck
import detach_kit as k
import mogul_blender as mb
import tow_kit as tk

HERE = os.path.dirname(os.path.abspath(__file__))
COLLECTION = "DetachableLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Detachable")

CHAIR_PARTS = tuple(k.POSES)
TYPE_PARTS = ("BaseTerminal", "TopTerminal", "Bullwheel", "TowerHead_Support", "TowerHead_Compression") + CHAIR_PARTS
SHARED_PARTS = ("Tower_MastSegment_L",)

# Design authoring targets (spec caps in brackets): terminal incl. wheel 9,000 [10,000], 25 m tower 1,100 [1,200],
# chairs open 290 / 360 / 430 [320 / 400 / 480], covered 400 / 500 / 610 [440 / 560 / 680].
TERMINAL_CAP = 9000
TOWER_CAP = 1100
OPEN_CAP = {"Quad": 290, "Six": 360, "Eight": 430}
COVERED_CAP = {"Quad": 400, "Six": 500, "Eight": 610}
SEAT_RANGES = {"Quad": (2.2, 2.5), "Six": (3.2, 3.6), "Eight": (4.3, 4.8)}


def name_of(kind, part, lod=None):
    base = f"Detachable_{part}" if kind is None else f"Detachable_{kind}_{part}"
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


def cover_material():
    """Viewport/render stand-in for MogulCoverGlass (Unity remaps it by name): smoked orange, see-through."""
    mat = bpy.data.materials.get(k.COVER_MATERIAL) or bpy.data.materials.new(k.COVER_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.75, 0.28, 0.05, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.45
    bsdf.inputs["Roughness"].default_value = 0.25
    try:
        mat.surface_render_method = "BLENDED"
    except (AttributeError, TypeError):
        pass
    try:
        mat.blend_method = "BLEND"
    except (AttributeError, TypeError):
        pass
    return mat


def finish(name, bm, tags, parent, collection):
    """tow_kit.finish, then COVER faces into their own slot (MogulCoverGlass). Cover faces carry the glass swatch UV."""
    cover = {f for f, t in tags.items() if t == k.COVER}
    for f in cover:
        tags[f] = "glass"
    order = list(bm.faces)
    flags = [f in cover for f in order]
    obj = tk.finish(name, bm, tags, parent, collection)
    if any(flags):
        me = obj.data
        me.materials.append(cover_material())
        slot = len(me.materials) - 1
        for poly, is_cover in zip(me.polygons, flags):
            if is_cover:
                poly.material_index = slot
    return obj


def _part_mesh(kind, part, lod):
    if kind is None:
        return k.tower_mast_segment_l(lod)
    spec = k.TYPES[kind]
    g = spec["gauge"]
    if part == "BaseTerminal":
        return k.base_terminal(g, lod)
    if part == "TopTerminal":
        return k.top_terminal(g, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, lod)
    if part.startswith("TowerHead"):
        return k.tower_head(g, part.endswith("Compression"), lod)
    bar, cover = k.POSES[part]
    return k.chair(spec["width"], spec["seats"], bar, cover, lod)


def _layout(kind, part):
    """Review layout: one row per type 60 m apart; terminals, heads, then the six chairs side by side."""
    if kind is None:
        return Vector((-20.0, 0.0, 0.6))
    row = list(k.TYPES).index(kind)
    if part in CHAIR_PARTS:
        x = 74 + 8.0 * CHAIR_PARTS.index(part)
        return Vector((x, -60.0 * row, 3.5))
    x = {"BaseTerminal": 0, "Bullwheel": 0, "TopTerminal": 34, "TowerHead_Support": 56, "TowerHead_Compression": 64}[part]
    z = 9.0 if part.startswith("TowerHead") else 0.0
    return Vector((x, -60.0 * row, z))


def build_all():
    """Every part, LOD0 and LOD1, in the DetachableLifts collection; writes the palette with the new swatches."""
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
            obj = finish(name_of(kind, part, lod), bm, tags, root, col)
            obj.hide_set(lod != 0)
            obj.hide_render = lod != 0
        if part in CHAIR_PARTS:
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


def _foundation(lod):
    obj = bpy.data.objects.get(f"ChairLift_Tower_Foundation_LOD{lod}")
    if obj is not None:
        return mb.triangles(obj)
    bm, _ = ck.tower_foundation(lod)
    n = sum(len(f.verts) - 2 for f in bm.faces)
    bm.free()
    return n


def tower_tris(kind, height, lod=0):
    segments = height - k.HEAD_OFFSET
    return _foundation(lod) + segments * _tris(None, "Tower_MastSegment_L", lod) + _tris(kind, "TowerHead_Support", lod)


def _verts(obj, swatch=None, slot=0):
    uv = obj.data.uv_layers.active.data
    want = mb.swatch_uv(swatch) if swatch else None
    out = []
    for poly in obj.data.polygons:
        if poly.material_index != slot:
            continue
        if want is not None:
            l0 = poly.loop_indices[0]
            if abs(uv[l0].uv[0] - want[0]) > 1e-4 or abs(uv[l0].uv[1] - want[1]) > 1e-4:
                continue
        out.extend(Vector(obj.data.vertices[i].co) for i in poly.vertices)
    return out


def _cover_slot(obj):
    names = [m.name for m in obj.data.materials]
    return names.index(k.COVER_MATERIAL) if k.COVER_MATERIAL in names else -1


def measurements(kind):
    spec = k.TYPES[kind]
    rim = _verts(_mesh(kind, "Bullwheel", 0), "galvanised")
    groove = max(math.hypot(p.x, p.y) for p in rim) - 0.05
    sheaves = _verts(_mesh(kind, "TowerHead_Support", 0), "rubber")
    sheave_x = sorted({round(abs(p.x), 2) for p in sheaves})
    pads = _verts(_mesh(kind, "Chair_BarUp", 0), k.PADDING)
    seat_width = max(p.x for p in pads) - min(p.x for p in pads)
    seat_top = max(p.z for p in pads if p.y > -0.3)
    floor = max(p.z for p in _verts(_mesh(kind, "BaseTerminal", 0), "rubber"))
    # The rail at the attach/detach point: the rail's centre at |y| = TERMINAL on the up side must be at x = gauge/2.
    rail = [p for p in _verts(_mesh(kind, "BaseTerminal", 0), k.STEEL) if abs(abs(p.y) - k.TERMINAL) < 0.01 and abs(p.z - k.RAIL_Z) < 0.2]
    up = [p.x for p in rail if p.x > 0]
    rail_x = (min(up) + max(up)) / 2 if up else float("nan")
    covered = _mesh(kind, "Chair_BarDown_CoverClosed", 0)
    cover = _verts(covered, slot=_cover_slot(covered))
    cover_width = max(p.x for p in cover) - min(p.x for p in cover)
    return {
        "bullwheel_diameter": 2 * groove,
        "sheave_centre_x": (min(sheave_x) + max(sheave_x)) / 2,
        "rail_x": rail_x,
        "seat_width": seat_width,
        "seat_above_loading": (k.CABLE_HEIGHT + seat_top) - floor,
        "grip_to_seat": -seat_top,
        "passing_gap": spec["gauge"] - cover_width,
        "sitting_points": len([o for o in bpy.data.objects[name_of(kind, "Chair_BarUp")].children if "SitPoint" in o.name]),
    }


def report(path=os.path.join(HERE, "report.txt")):
    lines = ["Detachable chairlift kit report (assets-detachable-chair-lift-models 4.1-4.5)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  FAIL ") + text)

    for part in SHARED_PARTS:
        t0, t1 = _tris(None, part, 0), _tris(None, part, 1)
        check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
    for kind, spec in k.TYPES.items():
        lines.append(f"{kind} (gauge {spec['gauge']} m, {spec['seats']} seats)")
        m = measurements(kind)
        check(abs(m["bullwheel_diameter"] - spec["gauge"]) <= 0.01, f"bullwheel diameter {m['bullwheel_diameter']:.3f} m")
        check(abs(m["sheave_centre_x"] - spec["gauge"] / 2) <= 0.01, f"head sheaves at x = +-{m['sheave_centre_x']:.3f} m")
        check(abs(m["rail_x"] - spec["gauge"] / 2) <= 0.01, f"rail at the attach/detach point x = {m['rail_x']:.3f} m (cable line)")
        lo, hi = SEAT_RANGES[kind]
        check(lo <= m["seat_width"] <= hi, f"seat width {m['seat_width']:.2f} m (spec {lo}-{hi})")
        check(0.45 <= m["seat_above_loading"] <= 0.55, f"seat {m['seat_above_loading']:.3f} m above the loading zone")
        check(abs(m["grip_to_seat"] - k.GRIP_TO_SEAT) < 1e-3, f"grip to seat {m['grip_to_seat']:.3f} m")
        check(m["passing_gap"] >= 1.5, f"passing covered chairs {m['passing_gap']:.2f} m apart")
        check(m["sitting_points"] == spec["seats"], f"{m['sitting_points']} sitting points")
        for part in TYPE_PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            if "Terminal" in part:
                t0w = t0 + _tris(kind, "Bullwheel", 0)
                check(t0w <= TERMINAL_CAP, f"{part}: LOD0 {t0} + wheel = {t0w} <= {TERMINAL_CAP}")
            elif part in CHAIR_PARTS:
                cap = COVERED_CAP[kind] if k.POSES[part][1] else OPEN_CAP[kind]
                check(t0 <= cap, f"{part}: LOD0 {t0} <= {cap}")
            else:
                lines.append(f"  --   {part}: LOD0 {t0}")
            check(t1 <= 0.3 * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
            if part in CHAIR_PARTS:
                has_cover = _cover_slot(_mesh(kind, part, 0)) >= 0
                check(has_cover == bool(k.POSES[part][1]), f"{part}: cover submesh {'present' if has_cover else 'absent'}")
        t25 = tower_tris(kind, 25)
        check(t25 <= TOWER_CAP, f"25 m tower {t25} <= {TOWER_CAP} (LOD1 {tower_tris(kind, 25, 1)})")
    materials = sorted({m.name for o in bpy.data.collections[COLLECTION].objects if o.type == "MESH" for m in o.data.materials})
    check(set(materials) <= {"MogulPalette", tk.ROOF_MATERIAL, k.COVER_MATERIAL}, f"materials {materials}")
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


def towers_review(col, origin, kind="Six"):
    """A 6 m and a 25 m tower with support heads and a 12 m compression tower, for the review render."""
    found = bpy.data.objects.get("ChairLift_Tower_Foundation_LOD0")
    for i, (height, head) in enumerate(((6, "Support"), (25, "Support"), (12, "Compression"))):
        base = Vector(origin) + Vector((i * 10.0, 0.0, 0.0))
        if found is not None:
            _instance(found, col, base, f"DT{i}_F")
        for s in range(height - k.HEAD_OFFSET):
            _instance(_mesh(None, "Tower_MastSegment_L", 0), col, base + Vector((0, 0, s)), f"DT{i}_S{s}")
        _instance(_mesh(kind, f"TowerHead_{head}", 0), col, base + Vector((0, 0, height)), f"DT{i}_H")


def _sit_markers(col, kind, part):
    """Small red markers at a chair's sitting points (empties do not render), to check them through a closed cover."""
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
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.14)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat)
        obj = bpy.data.objects.new(f"Marker_{e.name}", me)
        col.objects.link(obj)
        obj.location = root.location + e.location + Vector((0, 0, 0.14))


def review_stage():
    import build_chair as bc
    bc.review_stage()


def render(path, eye, target, lens=35.0, resolution=(1600, 900)):
    import build_chair as bc
    return bc.render(path, eye, target, lens, resolution)


def _view(distance, pitch_deg, target, yaw_deg=200.0):
    p, y = math.radians(pitch_deg), math.radians(yaw_deg)
    return Vector(target) + Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))) * distance


def _hide_others(hidden):
    """Hide (or show again) every other collection's objects so the review shows only this kit plus extras."""
    for c in bpy.data.collections:
        if c.name in (COLLECTION, "DetachableReview"):
            continue
        c.hide_render = hidden
        for o in c.objects:
            o.hide_set(hidden)


def render_reviews(folder=HERE):
    review_stage()
    col = _collection("DetachableReview")
    _clear(col)
    _hide_others(True)
    show_lod(0)
    towers_review(col, (-40.0, 0.0, 0.0))
    for kind in k.TYPES:
        top = bpy.data.objects[name_of(kind, "TopTerminal")]
        _instance(_mesh(kind, "Bullwheel", 0), col, top.location, f"DReview_{kind}_TopWheel")
        # Chairs in the terminals for scale: one in the base slow zone at the load line, one passing on the down side.
        spec = k.TYPES[kind]
        y = -60.0 * list(k.TYPES).index(kind)
        r = spec["gauge"] / 2
        _instance(_mesh(kind, "Chair_BarUp", 0), col, (r, y + k.LOAD_LINE, k.CABLE_HEIGHT), f"DReview_{kind}_LoadChair")
        _instance(_mesh(kind, "Chair_BarUp", 0), col, (-r, y + 9.0, k.CABLE_HEIGHT), f"DReview_{kind}_ReturnChair", math.pi)
        _instance(_mesh(kind, "Chair_BarUp", 0), col, (34 + r, y - k.UNLOAD_BEFORE, k.CABLE_HEIGHT), f"DReview_{kind}_UnloadChair")
    # The fixed-grip Quad base station next to the detachable Quad base for the "told apart" check, if loaded.
    quad = bpy.data.objects.get("ChairLift_Quad_BaseStation_LOD0")
    if quad is not None:
        _instance(quad, col, (-22.0, -220.0, 0.0), "DReview_FixedQuadBase")
        wheel = bpy.data.objects.get("ChairLift_Quad_Bullwheel_LOD0")
        if wheel is not None:
            _instance(wheel, col, (-22.0, -220.0, 0.0), "DReview_FixedQuadWheel")
        _instance(_mesh("Quad", "BaseTerminal", 0), col, (4.0, -220.0, 0.0), "DReview_DetachQuadBase")
        _instance(_mesh("Quad", "Bullwheel", 0), col, (4.0, -220.0, 0.0), "DReview_DetachQuadWheel")
    out = []
    out.append(render(os.path.join(folder, "kit_overview.png"), (40, -200, 60), (40, -60, 2), lens=38))
    for kind in k.TYPES:
        y = -60.0 * list(k.TYPES).index(kind)
        out.append(render(os.path.join(folder, f"{kind.lower()}_base_close.png"), (22, y + 30, 12), (1, y + 2, 3), lens=30))
        out.append(render(os.path.join(folder, f"{kind.lower()}_top_close.png"), (14, y - 32, 12), (34, y - 2, 3), lens=30))
        out.append(render(os.path.join(folder, f"{kind.lower()}_chairs_poses.png"), (94, y - 52, 9.0), (94, y, 1.5), lens=45))
    _sit_markers(col, "Quad", "Chair_BarDown_CoverClosed")
    cx = 74 + 8.0 * CHAIR_PARTS.index("Chair_BarDown_CoverClosed")
    out.append(render(os.path.join(folder, "chairs_closed_cover_sitpoints.png"), (cx + 2.5, 7.5, 3.0), (cx, 0, 0.8), lens=40))
    out.append(render(os.path.join(folder, "towers_6m_25m.png"), (-30, -42, 12), (-30, 0, 12), lens=35))
    if quad is not None:
        out.append(render(os.path.join(folder, "fixed_vs_detachable_quad_base.png"), (-8, -262, 24), (-8, -216, 2), lens=35))
    for d in (150, 350):
        target = (45, -60, 2)
        out.append(render(os.path.join(folder, f"kit_game_camera_{d}m.png"), _view(d, 42, target), target, lens=30))
    show_lod(1)
    out.append(render(os.path.join(folder, "kit_lod1.png"), (40, -200, 60), (40, -60, 2), lens=38))
    show_lod(0)
    _hide_others(False)
    return out


# --- export (task 4.7) ----------------------------------------------------------------------------------------


def export_all():
    """One FBX per part into Content/Models/Lifts/Detachable, the root moved to the origin while exporting."""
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


def save(path=os.path.join(HERE, "detachable_lifts.blend")):
    bpy.ops.wm.save_as_mainfile(filepath=path)
    return path
