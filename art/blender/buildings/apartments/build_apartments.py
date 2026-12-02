"""The 8 apartment designs (assets-apartment-assets design §6), assembled from apartment_kit.

Run inside Blender with art/blender and art/blender/buildings/apartments on sys.path:
    import build_apartments as ba; ba.build_all(); print(ba.report()); ba.export_all()

Each design is an empty "Apartment_{Size}_{Variant}" with four children:
    Apartment_{Size}_{Variant}_LOD0 / _LOD1                body (palette + MogulApartmentRoof)
    Apartment_{Size}_{Variant}_SnowCap_LOD0 / _LOD1        Heavy snow cap (palette "snow")
The impostor (12-triangle box card) is baked in Unity from the prefab (task 5.2).

How the designs differ from outside (design §6):
- Small: 1 level, gable to the front, one door, balcony on the gable end.
- Medium: 1 level, longer, roofed veranda (balcony) along the front.
- Double: Medium's body with 2 levels, two front doors either side of a stone pilaster, balconies on level 2.
- Large: 3 levels, cross-gable over the entrance, balconies on levels 2 and 3, a chimney.
- Luxurious: the same living body on a 3 m stone garage level (1 door Small/Medium, 2 Double/Large); the
  entrance moves to an exterior side stair (both sides on the Double, one per family).
"""
import math
import os

import bmesh
import bpy

import apartment_kit as k
import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
SIZES = {  # width X, depth Y, living levels
    "Small": (9.0, 8.0, 1),
    "Medium": (12.0, 9.0, 1),
    "Double": (12.0, 9.0, 2),
    "Large": (15.0, 11.0, 3),
}
VARIANTS = ("Regular", "Luxurious")
BUDGET = {"Small": 4000, "Medium": 4000, "Double": 6000, "Large": 8000}
COLLECTION = "Apartments"
SPACING_X = 28.0
SPACING_Y = 32.0


def name_of(size, variant):
    return f"Apartment_{size}_{variant}"


def _windows(bm, tags, sills, side, wall_pos, xs, z_c, detail, w=1.1, h=1.3, shutters=True):
    for a in xs:
        k.window(bm, tags, side, wall_pos, a, z_c, w, h, shutters=shutters, detail=detail)
        sills.append((side, wall_pos, a - w / 2 - 0.12, a + w / 2 + 0.12, z_c - h / 2 - 0.08, 0.11))


def assemble(size, variant, lod):
    """Returns (body bmesh, body tags, cap bmesh, cap tags)."""
    W, D, n = SIZES[size]
    lux = variant == "Luxurious"
    detail = lod == 0
    zb = k.LEVEL_H if lux else 0.0
    eave = zb + n * k.LEVEL_H
    bm, tags = bmesh.new(), {}
    rails, sills = [], []
    roofs = []  # kwargs for gable_roof / roof_snow_cap

    k.perimeter_beam(bm, tags, W, D)
    if lux:
        k.garage_level(bm, tags, W, D, doors=1 if size in ("Small", "Medium") else 2, detail=detail)

    # ---- storeys -------------------------------------------------------------------------------------------
    inset = 1.5 if size == "Medium" else 0.0
    for i in range(n):
        z0 = zb + i * k.LEVEL_H
        if n == 1:
            k.level_shell(bm, tags, W, D, z0, "timber", plinth=True, front_inset=inset, detail=detail)
        elif i == 0:
            k.level_shell(bm, tags, W, D, z0, "plaster", plinth=False, posts=False, detail=detail)
        else:
            k.level_shell(bm, tags, W, D, z0, "timber", plinth=False, detail=detail)

    front = -D / 2 + inset
    zc = [zb + i * k.LEVEL_H + 1.55 for i in range(n)]
    stair_sides = []
    if lux:
        stair_sides = ["left", "right"] if size == "Double" else ["right"]

    def side_windows(side, level, ys):
        pos = -W / 2 if side == "left" else W / 2
        if detail or level == n - 1:
            _windows(bm, tags, sills, side, pos, ys, zc[level], detail, w=1.0, h=1.2)

    if size == "Small":
        # front = gable end
        if lux:
            _windows(bm, tags, sills, "front", front, [-2.8, 0.0, 2.8], zc[0], detail)
        else:
            k.door(bm, tags, "front", front, 0.0, zb + 0.3, detail=detail)
            _windows(bm, tags, sills, "front", front, [-2.8, 2.8], zc[0], detail)
        _windows(bm, tags, sills, "back", D / 2, [-2.5, 2.5], zc[0], detail)
        side_windows("left", 0, [-1.8, 1.8])
        side_windows("right", 0, [-2.2] if lux else [-1.8, 1.8])
    elif size == "Medium":
        # roofed veranda along the front: deck, rail and posts carrying the eave
        k.box(bm, tags, (-W / 2, -D / 2, zb), (W / 2, front, zb + 0.3), "timber-dark", top=k.ROOF)
        rails.append(k.balcony(bm, tags, "front", front, 0.0, W / 2 - 0.05, zb + 0.3, depth=inset, detail=detail,
                               brackets=False))
        for x in (-W / 2 + 0.15, -2.0, 2.0, W / 2 - 0.15):
            k.box(bm, tags, (x - 0.12, -D / 2 + 0.03, zb + 0.3), (x + 0.12, -D / 2 + 0.27, eave), "timber-dark")
        if lux:
            _windows(bm, tags, sills, "front", front, [-3.5, -0.8, 2.2, 4.8], zc[0], detail)
        else:
            k.door(bm, tags, "front", front, -3.5, zb + 0.3, canopy=False, detail=detail)
            _windows(bm, tags, sills, "front", front, [-0.8, 2.2, 4.8], zc[0], detail)
        _windows(bm, tags, sills, "back", D / 2, [-4.0, -1.3, 1.3, 4.0], zc[0], detail)
        side_windows("left", 0, [0.2, 2.8])
        side_windows("right", 0, [3.2] if lux else [0.2, 2.8])
    elif size == "Double":
        # two homes: a stone pilaster between two front doors
        k.box(bm, tags, (-0.3, -D / 2 - 0.15, 0.0 if not lux else zb), (0.3, -D / 2, eave), "stone")
        if lux:
            _windows(bm, tags, sills, "front", front, [-4.8, -2.8, -1.4, 1.4, 2.8, 4.8], zc[0], detail, w=0.9)
        else:
            for x in (-2.8, 2.8):
                k.door(bm, tags, "front", front, x, zb + 0.3, detail=detail)
            _windows(bm, tags, sills, "front", front, [-4.8, -1.4, 1.4, 4.8], zc[0], detail, w=0.9)
        # level 2: balconies split by the pilaster, French windows behind them
        for x in (-3.05, 3.05):
            rails.append(k.balcony(bm, tags, "front", front, x, 2.7, zb + k.LEVEL_H, detail=detail))
        _windows(bm, tags, sills, "front", front, [-4.5, -1.6, 1.6, 4.5], zc[1], detail, h=1.6)
        for level in range(2):
            _windows(bm, tags, sills, "back", D / 2, [-4.5, -1.6, 1.6, 4.5], zc[level], detail)
            side_windows("left", level, [2.2] if (lux and level == 0) else [-2.0, 2.0])
            side_windows("right", level, [2.2] if (lux and level == 0) else [-2.0, 2.0])
    else:  # Large
        if lux:
            _windows(bm, tags, sills, "front", front, [-5.5, -2.6, 0.0, 2.6, 5.5], zc[0], detail)
        else:
            k.door(bm, tags, "front", front, 0.0, zb + 0.3, detail=detail)
            _windows(bm, tags, sills, "front", front, [-5.5, -2.6, 2.6, 5.5], zc[0], detail)
        for level in (1, 2):
            rails.append(k.balcony(bm, tags, "front", front, 0.0, W / 2 - 0.4, zb + level * k.LEVEL_H, detail=detail))
            _windows(bm, tags, sills, "front", front, [-5.5, -2.8, 0.0, 2.8, 5.5], zc[level], detail, h=1.6,
                     shutters=False)
        for level in range(3):
            _windows(bm, tags, sills, "back", D / 2, [-5.5, -2.8, 0.0, 2.8, 5.5], zc[level], detail)
            side_windows("left", level, [-3.0, 0.0, 3.0])
            side_windows("right", level, [3.0] if (lux and level == 0) else [-3.0, 0.0, 3.0])

    # ---- Luxurious entrance: exterior side stair(s) to a side door -----------------------------------------
    for side in stair_sides:
        pos = -W / 2 if side == "left" else W / 2
        y_door = k.side_stair(bm, tags, side, pos, D, zb, detail=detail)
        k.door(bm, tags, side, pos, y_door, zb + 0.05, w=1.0, canopy=detail, detail=detail)

    # ---- roof -------------------------------------------------------------------------------------------------
    if size == "Small":
        roofs.append(dict(cx=0.0, cy=0.0, length=D, span=W, eave_z=eave, along="y"))
        ridge = k.gable_roof(bm, tags, **roofs[0], ridge_cap=detail)
        for a in (-D / 2, D / 2):
            k.gable_wall(bm, tags, 0.0, 0.0, a, W, eave, ridge, "y")
        # balcony and French window on the front gable
        rails.append(k.balcony(bm, tags, "front", -D / 2, 0.0, 2.4, eave, detail=detail))
        k.window(bm, tags, "front", -D / 2 - 0.1, 0.0, eave + 0.78, 1.0, 1.4, shutters=False, detail=detail)
        k.window(bm, tags, "back", D / 2 + 0.1, 0.0, eave + 0.75, 0.8, 0.8, shutters=False, detail=detail)
        if detail:
            k.rafter_ends(bm, tags, D, W, eave, "y")
    else:
        roofs.append(dict(cx=0.0, cy=0.0, length=W, span=D, eave_z=eave, along="x"))
        ridge = k.gable_roof(bm, tags, **roofs[0], ridge_cap=detail)
        for a in (-W / 2, W / 2):
            k.gable_wall(bm, tags, 0.0, 0.0, a, D, eave, ridge, "x")
            if detail or size == "Large":
                k.window(bm, tags, "left" if a < 0 else "right", a - 0.1 if a < 0 else a + 0.1, 0.0, eave + 0.8, 0.9,
                         0.9, shutters=False, detail=detail)
        if detail:
            k.rafter_ends(bm, tags, W, D, eave, "x")
        if size == "Large":
            # cross-gable over the entrance, steeper than the main roof
            cross = dict(cx=0.0, cy=-D / 2 + 2.5, length=5.0, span=5.0, eave_z=eave, along="y", pitch=40.0,
                         over_side=0.6, over_gable=0.6)
            cross_ridge = k.gable_roof(bm, tags, **cross, ridge_cap=detail)
            roofs.append(cross)
            k.gable_wall(bm, tags, 0.0, -D / 2 + 2.5, -2.5, 5.0, eave, cross_ridge, "y")
            k.window(bm, tags, "front", -D / 2 - 0.1, 0.0, eave + 0.85, 1.2, 1.1, shutters=False, detail=detail)
            k.chimney(bm, tags, 4.0, 2.2, eave, ridge + 1.3, detail=detail)

    # ---- Heavy cap ----------------------------------------------------------------------------------------------
    cap, cap_tags = bmesh.new(), {}
    for r in roofs:
        k.roof_snow_cap(cap, cap_tags, lod=lod, **r)
    for seg in rails:
        k.snow_roll(cap, cap_tags, seg, width=0.14, height=0.16, lod=lod)
    if detail:
        for seg in sills:
            k.snow_roll(cap, cap_tags, seg, width=0.16, height=0.1, lod=1)
    return bm, tags, cap, cap_tags


def build_design(size, variant, collection):
    name = name_of(size, variant)
    root = k.empty(name, collection)
    for lod in (0, 1):
        bm, tags, cap, cap_tags = assemble(size, variant, lod)
        k.finish(f"{name}_LOD{lod}", bm, tags, root, collection)
        k.finish(f"{name}_SnowCap_LOD{lod}", cap, cap_tags, root, collection)
    return root


def _collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def clear():
    col = bpy.data.collections.get(COLLECTION)
    if col is not None:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def build_all():
    clear()
    col = _collection()
    for i, size in enumerate(SIZES):
        for j, variant in enumerate(VARIANTS):
            root = build_design(size, variant, col)
            root.location = (i * SPACING_X, j * SPACING_Y, 0.0)
    show(lod=0, heavy=False)
    return report()


def show(lod=0, heavy=False):
    """Viewport/render visibility for reviews: one LOD, with or without the Heavy cap."""
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        if o.type != "MESH":
            continue
        is_cap = "_SnowCap_" in o.name
        visible = o.name.endswith(f"_LOD{lod}") and (heavy or not is_cap)
        o.hide_set(not visible)
        o.hide_render = not visible


def _bounds(obj, faces=None):
    me = obj.data
    xs, ys, zs = [], [], []
    for poly in me.polygons:
        if faces is not None and not faces(poly):
            continue
        for vi in poly.vertices:
            v = me.vertices[vi].co
            xs.append(v.x)
            ys.append(v.y)
            zs.append(v.z)
    return (min(xs), min(ys), min(zs)), (max(xs), max(ys), max(zs))


def report():
    """Per design: wall extents vs footprint, roof overhang, level heights, triangles (Heavy cap included)."""
    lines = []
    ok = True
    for size, (W, D, n) in SIZES.items():
        for variant in VARIANTS:
            name = name_of(size, variant)
            body0 = bpy.data.objects[f"{name}_LOD0"]
            body1 = bpy.data.objects[f"{name}_LOD1"]
            cap0 = bpy.data.objects[f"{name}_SnowCap_LOD0"]
            cap1 = bpy.data.objects[f"{name}_SnowCap_LOD1"]
            t0 = mb.triangles(body0) + mb.triangles(cap0)
            t1 = mb.triangles(body1) + mb.triangles(cap1)
            roof_slot = 1
            (rx0, ry0, _), (rx1, ry1, rz1) = _bounds(body0, lambda p: p.material_index == roof_slot and 0.3 < p.normal.z < 0.98
                                                      and p.area > 4.0)
            overhang = max(-W / 2 - rx0, rx1 - W / 2, -D / 2 - ry0, ry1 - D / 2)
            levels = n + (1 if variant == "Luxurious" else 0)
            level_h = k.LEVEL_H
            budget = BUDGET[size]
            good = t0 <= budget and t1 <= 0.3 * budget and overhang <= 1.2 + 1e-3 and 2.8 <= level_h <= 3.2
            ok &= good
            lines.append(f"{name:28s} walls {W:.1f}x{D:.1f}  roof overhang {overhang:.2f} m  levels {levels} x {level_h:.1f} m"
                         f"  ridge {rz1:.2f} m  tris LOD0 {t0} / {budget}  LOD1 {t1} / {int(0.3 * budget)}"
                         f"  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export_all():
    """FBX per design into Content/Models/Buildings/Apartments (root at the origin while exporting).

    The exporter (forward -Z, up Y) maps Blender +Y to Unity +Z, so the mesh data is turned 180 deg about Z for
    the export: the front (Blender -Y) then faces Unity +Z as design §6 requires. The .blend keeps the -Y front."""
    from mathutils import Matrix
    turn = Matrix.Rotation(math.pi, 4, "Z")
    show(lod=0, heavy=True)
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for size in SIZES:
        for variant in VARIANTS:
            root = bpy.data.objects[name_of(size, variant)]
            saved = root.location.copy()
            root.location = (0.0, 0.0, 0.0)
            meshes = [c.data for c in root.children]
            for me in meshes:
                me.transform(turn)
            bpy.context.view_layer.update()
            try:
                paths.append(mb.export_fbx(root.name, os.path.join("Buildings", "Apartments")))
            finally:
                for me in meshes:
                    me.transform(turn)
                root.location = saved
    show(lod=0, heavy=False)
    return paths


def render_reviews(folder=HERE):
    """Every review image in art/blender/buildings/apartments (tasks 4.2-4.4)."""
    col = bpy.data.collections[COLLECTION]
    kit = bpy.data.collections.get("Kit")
    if kit is not None:
        kit.hide_viewport = kit.hide_render = True
    k.review_stage()
    bpy.context.scene.eevee.taa_render_samples = 32
    out = []
    # 4.2: the Regular set with the Heavy cap, front and back
    show(lod=0, heavy=True)
    for o in col.objects:
        if "Luxurious" in o.name and o.type == "MESH":
            o.hide_render = True
    out.append(k.render_review(os.path.join(folder, "regular_heavy_front.png"), (40, -95, 38), (42, 0, 3.0), lens=30))
    out.append(k.render_review(os.path.join(folder, "regular_heavy_back.png"), (44, 95, 38), (42, 0, 3.0), lens=30))
    # 4.3: Regular / Luxurious pairs side by side, bare roofs
    show(lod=0, heavy=False)
    saved = {}
    for i, size in enumerate(SIZES):
        for j, variant in enumerate(VARIANTS):
            r = bpy.data.objects[name_of(size, variant)]
            saved[r.name] = r.location.copy()
            r.location = (i * 52 + j * 24, 0, 0)
    out.append(k.render_review(os.path.join(folder, "pairs_regular_luxurious.png"), (90, -190, 60), (90, 0, 4.0),
                               lens=34, resolution=(2200, 800)))
    for n, loc in saved.items():
        bpy.data.objects[n].location = loc
    # 4.4: all 8 at Moderate from the default game camera (pitch 42 deg, FOV 60 deg) at 350 m and 150 m
    k.set_roof_look(True)
    c = (42.0, 16.0, 3.0)
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    for dist in (350, 150):
        eye = (c[0], c[1] - dist * math.cos(pitch), c[2] + dist * math.sin(pitch))
        out.append(k.render_review(os.path.join(folder, f"moderate_game_camera_{dist}m.png"), eye, c, lens=lens,
                                   resolution=(1920, 1080)))
    k.set_roof_look(False)
    return out
