"""Ski-school-specific parts on the detail kit (game-art-detail-ski-school design 1): the "SKI SCHOOL" lettering,
the rack with mixed skis and boards, the sagging netting run, the conveyor section, profile extrusions for the
plywood boards and figures, plus scene handling, the finish pipeline and the FBX export into
Content/Models/Services/SkiSchool/.

Used by build_garden.py and build_school.py in this folder (all run headless:
    blender -b --factory-startup --python art/blender/services/ski-school/build_<model>.py [-- --no-export ...]).

Walls, windows, door, lantern, roof, snow and props come from the shared building parts (`building_parts`) and the
detail kit (`detail_kit`). Every face carries a (swatch, kind[, roof]) detail tag; roof-tagged faces go to the
shared snow-collecting roof material, `snow` faces into the Heavy cap (mb.split_snow). Frame (Blender): 1 unit = 1 m,
Z up. LODs are separate objects named <Asset>[_<Part>]_LOD0 / _LOD1 / _LOD2 under one empty <Asset>. The
instructors are staff figures (game-art-detail-staff-uniforms), not built here.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings"), os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

EXPORT_FOLDER = os.path.join("Services", "SkiSchool")
ORANGE = ("instructor-orange", "plain")
DARK = ("timber-dark", "plain")
DARK_TOP = ("timber-dark", "plain", True)
NET = ("netting-orange", "fabric")
GALV = ("galvanised", "metal")
GALV_TOP = ("galvanised", "metal", True)
RUBBER = ("rubber", "plain")
GEAR = ["chair-steel", "signal-red", "lift-yellow", "graphite", "instructor-orange", "rental-blue", "motor-green"]


# --- lettering ---------------------------------------------------------------------------------------------------

# 3 x 5 block letters: rectangles (x0, z0, x1, z1) in letter units.
GLYPHS = {
    "S": [(0, 4, 3, 5), (0, 2, 1, 5), (0, 2, 3, 3), (2, 0, 3, 3), (0, 0, 3, 1)],
    "K": [(0, 0, 1, 5), (1, 2, 2, 3), (2, 3, 3, 5), (2, 0, 3, 2)],
    "I": [(1, 0, 2, 5), (0, 4, 3, 5), (0, 0, 3, 1)],
    "C": [(0, 0, 1, 5), (0, 4, 3, 5), (0, 0, 3, 1)],
    "H": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 2, 2, 3)],
    "O": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 4, 2, 5), (1, 0, 2, 1)],
    "L": [(0, 0, 1, 5), (1, 0, 3, 1)],
}


def lettering(bm, side, pos, text, a, z0, unit, d0, d1, tag=ORANGE):
    """Block letters standing `d0`..`d1` proud of a wall (`a` = centre along it)."""
    adv = 4 * unit
    x = a - (len(text) * adv - unit) / 2
    for ch in text:
        for a0, b0, a1, b1 in GLYPHS.get(ch, []):
            dk.wbox(bm, side, pos, x + a0 * unit, x + a1 * unit, z0 + b0 * unit, z0 + b1 * unit, d0, d1, tag)
        x += adv


# --- rack with mixed skis and boards ------------------------------------------------------------------------------


def _slab(bm, p0, p1, w, t, tag):
    """A thin plank from p0 to p1, `w` wide (along X) and `t` thick: skis and boards leaning on a rail."""
    dk.beam(bm, p0, p1, t, w, tag, up=(1, 0, 0))


def mixed_rack(b, x0, x1, y, seed=0):
    """Two posts and a rail at 1.1 m with skis (pairs), boards and pole pairs in mixed equipment colours leaning on
    it from the -Y side (LOD0); LOD1 a rail and a few coloured slabs. Records the rail's snow roll."""
    bm, lod = b.bm, b.lod
    for x in (x0, x1):
        dk.cbox(bm, (x - 0.06, y - 0.06, 0.0), (x + 0.06, y + 0.06, 1.2), DARK, c=0.01, lod=lod)
    dk.cbox(bm, (x0 - 0.04, y - 0.05, 1.05), (x1 + 0.04, y + 0.05, 1.15), DARK, c=0.01, lod=lod,
            over={"+z": DARK_TOP})
    b.roll((x0, y, 1.15), (x1, y, 1.15), 0.14, 0.08)
    n = 9 if lod == 0 else 4
    for i in range(n):
        x = x0 + 0.25 + i * (x1 - x0 - 0.5) / (n - 1)
        col = (GEAR[(i + seed) % len(GEAR)], "plain")
        kind = (i + seed) % 3      # 0 ski pair, 1 snowboard, 2 pole pair
        if lod > 0:
            _slab(bm, (x, y - 0.32, 0.0), (x, y - 0.06, 1.6), 0.16, 0.03, col)
        elif kind == 0:
            for dx in (-0.05, 0.05):
                _slab(bm, (x + dx, y - 0.32, 0.0), (x + dx, y - 0.06, 1.7), 0.07, 0.02, col)
        elif kind == 1:
            _slab(bm, (x, y - 0.35, 0.0), (x, y - 0.05, 1.45), 0.26, 0.025, col)
            _slab(bm, (x, y - 0.32, 0.4), (x, y - 0.25, 0.6), 0.2, 0.03, ("graphite", "plain"))  # binding
        else:
            for dx in (-0.04, 0.04):
                dk.tube(bm, [(x + dx, y - 0.25, 0.0), (x + dx, y - 0.07, 1.25)], 0.009, ("chair-steel", "metal"),
                        sides=4)


# --- profile extrusions (boards, arches, tunnel) -------------------------------------------------------------------


def prism(bm, outline, y0, y1, tag, rim=None, rim_up=0.35):
    """Extrudes a closed (x, z) outline (simple polygon, any winding) from y0 to y1 with outward normals; `rim` tags
    the side faces facing up (tops that collect snow). The two caps are n-gons, triangulated by `triangulate`."""
    area = sum(outline[i][0] * outline[(i + 1) % len(outline)][1] - outline[(i + 1) % len(outline)][0] * outline[i][1]
               for i in range(len(outline)))
    if area < 0:
        outline = list(reversed(outline))
    front = [bm.verts.new((x, y0, z)) for x, z in outline]
    back = [bm.verts.new((x, y1, z)) for x, z in outline]
    faces = [dk._face(bm, front, tag, Vector((0, -1, 0)) * (1 if y0 < y1 else -1)),
             dk._face(bm, back, tag, Vector((0, 1, 0)) * (1 if y0 < y1 else -1))]
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        dx, dz = outline[j][0] - outline[i][0], outline[j][1] - outline[i][1]
        out = Vector((dz, 0.0, -dx))          # CCW outline in (x, z): outward edge normal
        up = out.length > 1e-9 and out.normalized().z > rim_up
        faces.append(dk._face(bm, (front[i], front[j], back[j], back[i]), rim if (rim and up) else tag, out))
    return faces


def triangulate(bm):
    """Triangulates the n-gons (concave board outlines must not be left to the FBX importer); tags follow."""
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")


# --- netting run ---------------------------------------------------------------------------------------------------


def net_span(bm, a, b, z0, z1, segments, sag_top=0.10, sag_bottom=0.04, rope=True, lod=0):
    """One netting panel between two posts at plan points a, b: `segments` pieces along the span, the top edge
    dropping by `sag_top` and the bottom edge by `sag_bottom` at mid-span (parabola), both faces; a rubber top rope
    (tube r 1.2 cm) along the top edge on LOD0 (design 4)."""
    a, b = Vector((a[0], a[1], 0.0)), Vector((b[0], b[1], 0.0))
    d = (b - a)
    side = Vector((-d.y, d.x, 0.0)).normalized()
    tops, bots = [], []
    for i in range(segments + 1):
        t = i / segments
        s = 4 * t * (1 - t)
        p = a + d * t
        tops.append(p + Vector((0, 0, z1 - sag_top * s)))
        bots.append(p + Vector((0, 0, z0 + sag_bottom * s)))
    # The two faces stand 1 cm apart, each moved out along its own normal: coincident back-to-back faces occlude
    # each other in the AO bake and the orange net bakes near the AO floor (brick red; design review).
    gap = side * 0.005
    for i in range(segments):
        q = [bm.verts.new(v + gap) for v in (bots[i], bots[i + 1], tops[i + 1], tops[i])]
        dk._face(bm, q, NET, side)
        q = [bm.verts.new(v - gap) for v in (bots[i], bots[i + 1], tops[i + 1], tops[i])]
        dk._face(bm, q, NET, -side)
    if rope and lod == 0:
        dk.tube(bm, [v + Vector((0, 0, 0.012)) for v in tops], 0.012, RUBBER, sides=4)


# --- conveyor section ---------------------------------------------------------------------------------------------


def hoop_points(xl, xr, z_wall, top, n=4):
    """An arched hoop from the left wall top over the belt to the right one: straight legs, then a round arch."""
    cx, r = (xl + xr) / 2, (xr - xl) / 2
    spring = top - r
    pts = [(xl, z_wall), (xl, spring)]
    for i in range(1, n):
        ang = math.pi - math.pi * i / n
        pts.append((cx + r * math.cos(ang), spring + r * math.sin(ang)))
    return pts + [(xr, spring), (xr, z_wall)]


# --- scene, pipeline, export --------------------------------------------------------------------------------------

TURN = Matrix.Rotation(math.pi, 3, "Z")


def turn(bm):
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=TURN)
    for f in bm.faces:
        f.normal_update()


def collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)   # a clean view layer for the AO bake


def empty(name, col):
    o = bpy.data.objects.new(name, None)
    col.objects.link(o)
    return o


def roof_first(obj):
    """Moves the MogulDetailRoof slot to index 0 (as the lodging and apartment builds)."""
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


def finish_part(bm, name, root, col, bake=True, split=False, ground=True, samples=32):
    """Triangulates, writes the object, runs mb.finish, splits the snow cap (`split`), puts the roof slot first and
    bakes the AO. Returns (body, cap or None)."""
    triangulate(bm)
    untagged = len(dk.untagged_faces(bm))
    if untagged:
        print(f"[ski-school] {name}: {untagged} untagged faces")
    body = dk.to_object(bm, name, root, col)
    mb.finish(body)
    cap = mb.split_snow(body) if split else None
    roof_first(body)
    if bake:
        mb.bake_ao(body, cap, ground=ground, samples=samples)
    return body, cap


def lod_objects(root, lod):
    return [c for c in root.children if c.type == "MESH" and mb.lod_of(c.name) == lod]


def tris(objs):
    return sum(mb.triangles(o) for o in objs)


def bounds(objs):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


def materials(objs):
    return sorted({m.name for o in objs for m in o.data.materials if m is not None})


def show(col, lod, heavy=False):
    for o in col.all_objects:
        if o.type == "MESH" and "_LOD" in o.name:
            hidden = mb.lod_of(o.name) != lod or (not heavy and "_SnowCap_" in o.name)
            o.hide_set(hidden)
            o.hide_render = hidden


def export(root_name):
    """Exports the empty and its children at the origin, all MogulDetail_* slots merged into one."""
    import build_apartments as ba
    root = bpy.data.objects[root_name]
    saved = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    kids = [c for c in root.children_recursive if c.type == "MESH"]
    for o in kids:
        o.hide_set(False)
        o.hide_render = False
    bpy.context.view_layer.update()
    slots = [ba.merge_detail_slots(m) for m in kids]
    try:
        return mb.export_fbx(root_name, EXPORT_FOLDER)
    finally:
        for m, s in zip(kids, slots):
            ba.restore_slots(m, s)
        root.location = saved


def args():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def save(path):
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
    print("SAVED", path)
