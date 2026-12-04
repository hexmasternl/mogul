"""Shared helpers for the ski school models (assets-ski-school design §8): solids, scene handling, report bounds and
the FBX export into Content/Models/Services/SkiSchool/.

Used by build_garden.py, build_school.py and build_instructors.py in this folder (all run headless:
    blender -b --factory-startup --python art/blender/services/ski-school/build_<model>.py [-- --no-export --no-render]).

Frame (Blender): 1 unit = 1 m, Z up. Objects stand on the origin. Every model uses only the palette material and the
shared building roof slot "MogulBuildingRoof" (Unity remaps it to BuildingRoof_{level}). LODs are separate objects
named <Asset>[_<Part>]_LOD0 / _LOD1 / _LOD2 under one empty <Asset>.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix  # noqa: E402

import apartment_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402

k.ROOF_MATERIAL = "MogulBuildingRoof"   # the shared building roof slot (as hotels and service buildings)
ROOF = k.ROOF
SNOW = k.SNOW
EXPORT_FOLDER = os.path.join("Services", "SkiSchool")

box = k.box
hexa = k.hexa


def _tag(bm, tags, faces, swatch):
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        tags[f] = swatch
    return faces


def prism_y(bm, tags, outline, y0, y1, swatch, rim=None):
    """Extrudes a closed (x, z) outline (simple polygon, any winding) from y0 to y1. `rim` paints the side faces
    that face upwards (board tops collect snow)."""
    front = [bm.verts.new((x, y0, z)) for x, z in outline]
    back = [bm.verts.new((x, y1, z)) for x, z in outline]
    n = len(outline)
    faces = [bm.faces.new(front), bm.faces.new(list(reversed(back)))]
    sides = []
    for i in range(n):
        j = (i + 1) % n
        sides.append(bm.faces.new((front[i], front[j], back[j], back[i])))
    _tag(bm, tags, faces + sides, swatch)
    if rim is not None:
        for f in sides:
            f.normal_update()
            if f.normal.z > 0.35:
                tags[f] = rim
    return faces + sides


def loft_z(bm, tags, rings, swatch, caps=True):
    """Closed rings [(z, [(x, y), ...]), ...] stacked along Z (limbs, torso, head)."""
    vs = [[bm.verts.new((x, y, z)) for x, y in ring] for z, ring in rings]
    n = len(vs[0])
    faces = []
    for r0, r1 in zip(vs, vs[1:]):
        for i in range(n):
            j = (i + 1) % n
            faces.append(bm.faces.new((r0[i], r0[j], r1[j], r1[i])))
    if caps:
        faces.append(bm.faces.new(list(reversed(vs[0]))))
        faces.append(bm.faces.new(vs[-1]))
    return _tag(bm, tags, faces, swatch)


def ellipse(cx, cy, rx, ry, n, start=0.0):
    return [(cx + rx * math.cos(start + 2 * math.pi * i / n), cy + ry * math.sin(start + 2 * math.pi * i / n))
            for i in range(n)]


def bar(bm, tags, p0, p1, r, swatch, n=4):
    """A straight bar of n sides from p0 to p1 (any direction)."""
    from mathutils import Vector
    a, b = Vector(p0), Vector(p1)
    d = (b - a).normalized()
    side = d.cross(Vector((0, 0, 1)))
    if side.length < 1e-4:
        side = Vector((1, 0, 0))
    side.normalize()
    up = side.cross(d).normalized()
    r0, r1 = [], []
    for i in range(n):
        ang = 2 * math.pi * (i + 0.5) / n
        off = side * (r * math.cos(ang)) + up * (r * math.sin(ang))
        r0.append(bm.verts.new(a + off))
        r1.append(bm.verts.new(b + off))
    faces = [bm.faces.new((r0[i], r0[(i + 1) % n], r1[(i + 1) % n], r1[i])) for i in range(n)]
    faces.append(bm.faces.new(list(reversed(r0))))
    faces.append(bm.faces.new(r1))
    return _tag(bm, tags, faces, swatch)


def finish(name, bm, tags, parent, col):
    """Triangulates the n-gons here (concave board outlines must not be left to the FBX importer), then k.finish."""
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        res = bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
        for new, old in res["face_map"].items():
            if old in tags:
                tags[new] = tags[old]
    return k.finish(name, bm, tags, parent, col)


def collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def lod_objects(root, lod):
    return [c for c in root.children if c.type == "MESH" and c.name.endswith(f"_LOD{lod}")]


def tris(objs):
    return sum(mb.triangles(o) for o in objs)


def bounds(objs):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


def materials(objs):
    return sorted({m.name for o in objs for m in o.data.materials if m is not None})


def show(col, lod):
    for o in col.all_objects:
        if o.type == "MESH" and "_LOD" in o.name:
            hidden = not o.name.endswith(f"_LOD{lod}")
            o.hide_set(hidden)
            o.hide_render = hidden


def export(root_name, turn=False):
    """Exports the empty and its children at the origin. `turn` rotates the mesh data 180° about Z so the Blender
    front (-Y) faces Unity +Z (as the apartments and service buildings)."""
    root = bpy.data.objects[root_name]
    rot = Matrix.Rotation(math.pi, 4, "Z")
    saved = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    kids = [c for c in root.children_recursive if c.type == "MESH"]
    for o in kids:
        o.hide_set(False)
        o.hide_render = False
    if turn:
        for me in {o.data for o in kids}:
            me.transform(rot)
    bpy.context.view_layer.update()
    try:
        return mb.export_fbx(root_name, EXPORT_FOLDER)
    finally:
        if turn:
            for me in {o.data for o in kids}:
                me.transform(rot)
        root.location = saved


def args():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def save(path):
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
    print("SAVED", path)
