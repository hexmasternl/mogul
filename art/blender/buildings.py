"""The two mountain shacks: a mountain hut and a hay barn, each with LOD0 and LOD1.

Run inside Blender: import this module, then build_all(); export_all() writes the FBX files to
game/Assets/Mogul/Content/Models/Buildings/.
Walls use the shared palette. Roof faces use a second material, "MogulRoofSlate" (hut) or "MogulRoofTimber"
(barn); Unity remaps those to Mogul/SnowLit materials, so the roofs collect snow while walls never do.
The front (door side) faces Blender -Y. Footprints fit the 9 m levelled pad of a shack site.
Budgets (design section 13): <= 3,000 / 800 tris.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
ROOF = "ROOF"
ROOF_COLOURS = {"MogulRoofSlate": mb.COLOURS["slate"], "MogulRoofTimber": mb.COLOURS["timber-dark"]}


def _root(name):
    root = bpy.data.objects.get(name)
    if root is None:
        root = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(root)
    return root


def _outward(faces, centre):
    for f in faces:
        f.normal_update()
        if (f.calc_center_median() - centre).dot(f.normal) < 0:
            f.normal_flip()
            f.normal_update()


def _hexa(bm, tags, corners, swatch, top=None):
    """Six-sided solid from 8 corners: bottom 4 then top 4, both in the same winding order."""
    v = [bm.verts.new(c) for c in corners]
    quads = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    faces = [bm.faces.new([v[i] for i in q]) for q in quads]
    centre = sum((Vector(c) for c in corners), Vector()) / 8
    _outward(faces, centre)
    for k, f in enumerate(faces):
        tags[f] = top if (top is not None and k == 1) else swatch
    return faces


def box(bm, tags, lo, hi, swatch, top=None):
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    return _hexa(bm, tags, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], swatch, top)


def gable_roof(bm, tags, length, width, eave_z, pitch_deg, over_side, over_gable, thick, ridge_cap=None):
    """Two roof slabs along X meeting at the ridge; every face of the slabs is roof material."""
    t = math.tan(math.radians(pitch_deg))
    half = width / 2 + over_side
    ridge_z = eave_z + (width / 2) * t
    x0, x1 = -length / 2 - over_gable, length / 2 + over_gable
    low = ridge_z - half * t
    for s in (-1, 1):
        ye = s * half
        _hexa(bm, tags, [(x0, 0, ridge_z), (x1, 0, ridge_z), (x1, ye, low), (x0, ye, low),
                         (x0, 0, ridge_z + thick), (x1, 0, ridge_z + thick), (x1, ye, low + thick),
                         (x0, ye, low + thick)], ROOF)
    if ridge_cap:
        box(bm, tags, (x0, -0.12, ridge_z + thick - 0.02), (x1, 0.12, ridge_z + thick + 0.08), ROOF)
    return ridge_z


def gable_wall(bm, tags, x, width, eave_z, ridge_z, depth, swatch):
    """Triangular wall piece under the roof at one gable end."""
    pts = []
    for dx in (-depth / 2, depth / 2):
        pts += [Vector((x + dx, -width / 2, eave_z)), Vector((x + dx, width / 2, eave_z)), Vector((x + dx, 0, ridge_z))]
    v = [bm.verts.new(p) for p in pts]
    faces = [bm.faces.new((v[0], v[1], v[2])), bm.faces.new((v[3], v[4], v[5])),
             bm.faces.new((v[0], v[1], v[4], v[3])), bm.faces.new((v[1], v[2], v[5], v[4])),
             bm.faces.new((v[2], v[0], v[3], v[5]))]
    _outward(faces, sum(pts, Vector()) / 6)
    for f in faces:
        tags[f] = swatch


def window(bm, tags, centre, axis, w, h, shutters):
    """A window on a wall facing along axis (unit X or Y vector): frame, lit pane and optional shutters."""
    out = Vector(axis)
    side = Vector((-out.y, out.x, 0))
    c = Vector(centre)

    def slab(c0, half_side, half_h, depth, swatch):
        a = c0 - side * half_side
        b = c0 + side * half_side
        lo = Vector((min(a.x, b.x, (a + out * depth).x), min(a.y, b.y, (a + out * depth).y), c0.z - half_h))
        hi = Vector((max(a.x, b.x, (b + out * depth).x), max(a.y, b.y, (b + out * depth).y), c0.z + half_h))
        box(bm, tags, lo, hi, swatch)

    slab(c, w / 2 + 0.08, h / 2 + 0.08, 0.06, "timber-dark")
    slab(c + out * 0.06, w / 2, h / 2, 0.02, "window")
    slab(c + out * 0.06 - Vector((0, 0, h / 2 + 0.1)), w / 2 + 0.15, 0.04, 0.16, "timber-dark")  # sill
    if shutters:
        for s in (-1, 1):
            slab(c + side * s * (w / 2 + 0.08 + w / 4) + out * 0.02, w / 4, h / 2 + 0.05, 0.05, "timber")


def _finish(name, bm, tags, parent, roof_material):
    swatches = [tags[f] for f in bm.faces]
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    for swatch in set(swatches) - {ROOF}:
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    roof = bpy.data.materials.get(roof_material) or bpy.data.materials.new(roof_material)
    roof.use_nodes = True
    bsdf = next(n for n in roof.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    hexcode = ROOF_COLOURS[roof_material]
    srgb = [int(hexcode[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    bsdf.inputs["Base Color"].default_value = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb] + [1.0]
    if not me.materials:
        me.materials.append(mb.palette_material())
    me.materials.append(roof)
    for poly, s in zip(me.polygons, swatches):
        if s == ROOF:
            poly.material_index = 1
    return obj


# ---------------------------------------------------------------------------------------------------------


def mountain_hut(lod):
    """Stone ground floor, log upper floor with crossed corners, slate roof at 24°, balcony, chimney."""
    rng = random.Random(9001)
    name = "MountainHut"
    root = _root(name)
    bm, tags = bmesh.new(), {}
    L, W = 8.4, 6.6           # walls along X (gable ends at +-X) and Y (front at -Y)
    stone_top, eave = 2.9, 5.3
    detail = lod == 0
    box(bm, tags, (-L / 2 - 0.1, -W / 2 - 0.1, -0.4), (L / 2 + 0.1, W / 2 + 0.1, stone_top), "rock", top="rock-dark")
    box(bm, tags, (-L / 2, -W / 2, stone_top), (L / 2, W / 2, eave), "timber")
    ridge = gable_roof(bm, tags, L, W, eave, 24, 1.1, 0.9, 0.28, ridge_cap=detail)
    for x in (-L / 2, L / 2):
        gable_wall(bm, tags, x, W, eave, ridge, 0.24, "timber")
    if detail:
        # Log ends sticking out at the corners of the log floor, and log seams on the long walls.
        for sx in (-1, 1):
            for sy in (-1, 1):
                for k in range(6):
                    z = stone_top + 0.1 + k * 0.38
                    box(bm, tags, (sx * L / 2 - 0.18 + sx * 0.18, sy * W / 2 - 0.12, z),
                        (sx * L / 2 + 0.18 + sx * 0.18, sy * W / 2 + 0.12, z + 0.3), "timber-dark")
        for sy in (-1, 1):
            for k in range(1, 6):
                z = stone_top + k * 0.4
                box(bm, tags, (-L / 2, sy * W / 2 - 0.02, z - 0.03), (L / 2, sy * W / 2 + 0.02, z), "timber-dark")
        # Rafter ends under the eaves.
        for k in range(9):
            x = -L / 2 + k * L / 8
            for sy in (-1, 1):
                box(bm, tags, (x - 0.08, sy * (W / 2) - 0.1, eave - 0.22), (x + 0.08, sy * (W / 2 + 1.0), eave - 0.06), "timber-dark")
        # Door with a small porch roof, windows with shutters, balcony on the front gable side.
        box(bm, tags, (-0.6, -W / 2 - 0.16, 0), (0.6, -W / 2 - 0.04, 2.2), "timber-dark")
        box(bm, tags, (-1.0, -W / 2 - 0.12, -0.4), (1.0, -W / 2 - 1.2, 0.15), "rock-dark", top="rock")
        for x in (-2.8, 2.6):
            window(bm, tags, (x, -W / 2 - 0.1, 1.6), (0, -1, 0), 0.9, 0.8, True)
        for x in (-2.6, 0.0, 2.6):
            window(bm, tags, (x, -W / 2, 4.1), (0, -1, 0), 0.8, 0.9, True)
        for x in (-2.0, 2.0):
            window(bm, tags, (x, W / 2 + 0.1, 1.6), (0, 1, 0), 0.8, 0.7, False)
            window(bm, tags, (x, W / 2, 4.1), (0, 1, 0), 0.8, 0.8, True)
        for y in (-1.6, 1.6):
            window(bm, tags, (L / 2 + 0.1, y, 1.6), (1, 0, 0), 0.8, 0.7, True)
            window(bm, tags, (-L / 2 - 0.1, y, 1.6), (-1, 0, 0), 0.8, 0.7, True)
        window(bm, tags, (L / 2, 0, 4.4), (1, 0, 0), 0.7, 0.7, True)
        window(bm, tags, (-L / 2, 0, 4.4), (-1, 0, 0), 0.7, 0.7, True)
        # Balcony: floor, rail and posts along the front of the log floor.
        by = -W / 2 - 1.0
        box(bm, tags, (-L / 2 + 0.3, by, stone_top - 0.15), (L / 2 - 0.3, -W / 2, stone_top), "timber-dark", top="timber")
        box(bm, tags, (-L / 2 + 0.3, by, stone_top + 0.9), (L / 2 - 0.3, by + 0.08, stone_top + 1.0), "timber-dark")
        box(bm, tags, (-L / 2 + 0.3, by, stone_top + 0.15), (L / 2 - 0.3, by + 0.04, stone_top + 0.7), "timber")
        for k in range(8):
            x = -L / 2 + 0.35 + k * (L - 0.7) / 7
            box(bm, tags, (x - 0.05, by, stone_top), (x + 0.05, by + 0.1, stone_top + 1.0), "timber-dark")
        # Chimney with a cap, a bench by the door and a stack of firewood under the eaves.
        cx, cy = 1.8, 1.2
        box(bm, tags, (cx - 0.35, cy - 0.35, eave), (cx + 0.35, cy + 0.35, ridge + 0.9), "rock", top="rock-dark")
        box(bm, tags, (cx - 0.45, cy - 0.45, ridge + 0.9), (cx + 0.45, cy + 0.45, ridge + 1.0), "slate")
        box(bm, tags, (1.0, -W / 2 - 0.55, 0.42), (2.4, -W / 2 - 0.15, 0.5), "timber")
        for x in (1.1, 2.3):
            box(bm, tags, (x - 0.04, -W / 2 - 0.5, 0), (x + 0.04, -W / 2 - 0.2, 0.42), "timber-dark")
        for k in range(5):
            z = k * 0.22
            box(bm, tags, (-L / 2 - 0.7, -2.4 + rng.uniform(-0.05, 0.05), z), (-L / 2 - 0.15, 2.4, z + 0.2),
                "timber" if k % 2 else "bark")
    else:
        box(bm, tags, (-0.6, -W / 2 - 0.05, 0), (0.6, -W / 2, 2.2), "timber-dark")
        for x in (-2.6, 0.0, 2.6):
            box(bm, tags, (x - 0.4, -W / 2 - 0.05, 3.65), (x + 0.4, -W / 2, 4.55), "window")
        for x in (-2.8, 2.6):
            box(bm, tags, (x - 0.45, -W / 2 - 0.15, 1.2), (x + 0.45, -W / 2 - 0.1, 2.0), "window")
        box(bm, tags, (-L / 2 + 0.3, -W / 2 - 1.0, stone_top - 0.15), (L / 2 - 0.3, -W / 2, stone_top + 1.0), "timber-dark")
        box(bm, tags, (1.45, 0.85, eave), (2.15, 1.55, ridge + 1.0), "rock")
    return _finish(f"{name}_LOD{lod}", bm, tags, root, "MogulRoofSlate")


def hay_barn(lod):
    """Plank barn on stone corner piers, timber-shingle roof at 30°, big double door and hay under the gable."""
    name = "HayBarn"
    root = _root(name)
    bm, tags = bmesh.new(), {}
    L, W = 6.4, 5.2
    floor, eave = 0.7, 4.0
    detail = lod == 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, tags, (sx * L / 2 - 0.35, sy * W / 2 - 0.35, -0.4), (sx * L / 2 + 0.35, sy * W / 2 + 0.35, floor),
                "rock", top="rock-dark")
    if detail:
        for x in (0.0,):
            for sy in (-1, 1):
                box(bm, tags, (x - 0.3, sy * W / 2 - 0.3, -0.4), (x + 0.3, sy * W / 2 + 0.3, floor), "rock-dark")
    box(bm, tags, (-L / 2, -W / 2, floor), (L / 2, W / 2, eave), "timber")
    ridge = gable_roof(bm, tags, L, W, eave, 30, 0.7, 0.6, 0.22, ridge_cap=detail)
    for x in (-L / 2, L / 2):
        gable_wall(bm, tags, x, W, eave, ridge, 0.2, "timber")
    if detail:
        # Vertical battens over the plank walls, a gap under the gables showing hay.
        n = 12
        for k in range(n + 1):
            x = -L / 2 + k * L / n
            for sy in (-1, 1):
                box(bm, tags, (x - 0.05, sy * W / 2 - 0.03, floor), (x + 0.05, sy * W / 2 + 0.03, eave), "timber-dark")
        for k in range(10):
            y = -W / 2 + 0.2 + k * (W - 0.4) / 9
            for sx in (-1, 1):
                box(bm, tags, (sx * L / 2 - 0.03, y - 0.05, floor), (sx * L / 2 + 0.03, y + 0.05, eave), "timber-dark")
        for sx in (-1, 1):
            box(bm, tags, (sx * L / 2 - 0.05, -0.9, eave + 0.25), (sx * L / 2 + 0.05, 0.9, eave + 0.9), "hay")
        # Double door with cross braces, a ramp up to it, and corner posts.
        box(bm, tags, (-1.3, -W / 2 - 0.1, floor), (1.3, -W / 2 - 0.02, 3.2), "timber-dark")
        for s in (-1, 1):
            box(bm, tags, (s * 0.65 - 0.55, -W / 2 - 0.16, 1.9), (s * 0.65 + 0.55, -W / 2 - 0.1, 2.05), "timber")
            box(bm, tags, (s * 0.65 - 0.55, -W / 2 - 0.16, 1.0), (s * 0.65 + 0.55, -W / 2 - 0.1, 1.15), "timber")
        box(bm, tags, (-0.04, -W / 2 - 0.18, floor), (0.04, -W / 2 - 0.1, 3.2), "timber")
        _hexa(bm, tags, [(-1.3, -W / 2 - 1.6, -0.1), (1.3, -W / 2 - 1.6, -0.1), (1.3, -W / 2, -0.1), (-1.3, -W / 2, -0.1),
                         (-1.3, -W / 2 - 1.6, 0.0), (1.3, -W / 2 - 1.6, 0.0), (1.3, -W / 2, floor), (-1.3, -W / 2, floor)],
              "timber-dark", top="timber")
        for sx in (-1, 1):
            for sy in (-1, 1):
                box(bm, tags, (sx * L / 2 - 0.12, sy * W / 2 - 0.12, floor), (sx * L / 2 + 0.12, sy * W / 2 + 0.12, eave),
                    "timber-dark")
        # Rafter ends.
        for k in range(7):
            x = -L / 2 + k * L / 6
            for sy in (-1, 1):
                box(bm, tags, (x - 0.07, sy * (W / 2) - 0.1, eave - 0.18), (x + 0.07, sy * (W / 2 + 0.6), eave - 0.05),
                    "timber-dark")
    else:
        box(bm, tags, (-1.3, -W / 2 - 0.05, floor), (1.3, -W / 2, 3.2), "timber-dark")
    return _finish(f"{name}_LOD{lod}", bm, tags, root, "MogulRoofTimber")


BUILDINGS = [("MountainHut", mountain_hut), ("HayBarn", hay_barn)]


def build_all(y=-55.0):
    names = [b[0] for b in BUILDINGS]
    for o in list(bpy.data.objects):
        if o.name in names or o.name.split("_LOD")[0] in names:
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)
    report = []
    for i, (name, make) in enumerate(BUILDINGS):
        lods = [make(lod) for lod in (0, 1)]
        bpy.data.objects[name].location = (i * 16.0, y, 0)
        lods[1].location = (0, -14.0, 0)
        tris = [mb.triangles(o) for o in lods]
        report.append((name, tris, [round(d, 2) for d in lods[0].dimensions],
                       "ok" if tris[0] <= 3000 and tris[1] <= 800 else "OVER"))
    return report


def export_all():
    return [mb.export_fbx(b[0], "Buildings") for b in BUILDINGS]
