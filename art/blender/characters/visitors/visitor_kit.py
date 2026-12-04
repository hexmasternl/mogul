"""Shared helpers for the visitor characters (assets-visitor-characters design §3, §5, §7).

Frame (Blender): 1 unit = 1 m, Z up, the figure FACES -Y, its left side is +X, pivot between the feet on the ground.
Rest pose is a T-pose. Everything is modelled at MALE proportions (1.80 m) and the female versions go through
`female_map`, which is also applied to the female rig's joints, so both proportions share one bone hierarchy.

Per vertex (design §5):
- int attribute "region" (0 Jacket, 1 Trousers, 2 Headwear, 3 Accent, 4 Equipment, 5 Skin, 6 Hair, 7 fixed colour)
  and int attribute "swatch" (MogulPalette index of a fixed-colour part, else 0);
- colour attribute "Region" (FLOAT_COLOR, point domain): R = region / 255, G = swatch / 255. This is the one the
  game reads (export it linear, task 4.1);
- colour attribute "Preview" (BYTE_COLOR): neutral review colours per region, only for renders.
Skinning: vertex groups named after the rig's bones, at most 4 weights (LOD0), 2 (LOD1) and 1 (LOD2) per vertex.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
if ART not in sys.path:
    sys.path.insert(0, ART)
import mogul_blender as mb  # noqa: E402

JACKET, TROUSERS, HEADWEAR, ACCENT, EQUIPMENT, SKIN, HAIR, FIXED = range(8)
REGION_NAMES = ["Jacket", "Trousers", "Headwear", "Accent", "Equipment", "Skin", "Hair", "Fixed"]
PREVIEW = {  # neutral review colours, the same for every character
    JACKET: (0.62, 0.64, 0.68), TROUSERS: (0.32, 0.34, 0.38), HEADWEAR: (0.85, 0.85, 0.82),
    ACCENT: (0.18, 0.18, 0.2), EQUIPMENT: (0.45, 0.42, 0.40), SKIN: (0.85, 0.66, 0.53), HAIR: (0.36, 0.25, 0.17),
}
HEIGHT = {"Female": 1.68, "Male": 1.80}
FZ = HEIGHT["Female"] / HEIGHT["Male"]

# Shared rig: 24 body bones + 4 gear bones. (name, head, tail, parent) at male proportions.
_SIDE = [
    ("Clavicle", (0.03, 0.0, 1.42), (0.17, 0.0, 1.43), "Chest"),
    ("UpperArm", (0.19, 0.0, 1.42), (0.47, 0.0, 1.42), "Clavicle"),
    ("ForeArm", (0.47, 0.0, 1.42), (0.72, 0.0, 1.42), "UpperArm"),
    ("Hand", (0.72, 0.0, 1.42), (0.88, 0.0, 1.42), "ForeArm"),
    ("Thigh", (0.10, 0.0, 0.95), (0.10, 0.0, 0.52), "Hips"),
    ("Shin", (0.10, 0.0, 0.52), (0.10, 0.0, 0.09), "Thigh"),
    ("Foot", (0.10, 0.0, 0.09), (0.10, -0.11, 0.03), "Shin"),
    ("Toe", (0.10, -0.11, 0.03), (0.10, -0.19, 0.03), "Foot"),
    ("Gear_Hand", (0.80, 0.0, 1.42), (0.80, -0.10, 1.42), "Hand"),
    ("Gear_Foot", (0.10, -0.03, 0.0), (0.10, -0.13, 0.0), "Foot"),
]
BONES = [
    ("Root", (0, 0, 0), (0, 0, 0.12), None),
    ("Hips", (0, 0, 0.95), (0, 0, 1.03), "Root"),
    ("Spine", (0, 0, 1.03), (0, 0, 1.13), "Hips"),
    ("Spine1", (0, 0, 1.13), (0, 0, 1.23), "Spine"),
    ("Spine2", (0, 0, 1.23), (0, 0, 1.33), "Spine1"),
    ("Chest", (0, 0, 1.33), (0, 0, 1.45), "Spine2"),
    ("Neck", (0, 0, 1.45), (0, 0, 1.56), "Chest"),
    ("Head", (0, 0, 1.56), (0, 0, 1.80), "Neck"),
]
for _sfx, _sx in ((".L", 1), (".R", -1)):
    for _n, _h, _t, _p in _SIDE:
        _par = _p if _p in ("Chest", "Hips") else _p + _sfx
        BONES.append((_n + _sfx, (_h[0] * _sx, _h[1], _h[2]), (_t[0] * _sx, _t[1], _t[2]), _par))
BONE_NAMES = [b[0] for b in BONES]
BONE_INDEX = {n: i for i, n in enumerate(BONE_NAMES)}


def female_map(p):
    """Male-space point -> female proportions: 1.68 m tall, shoulders 10 % narrower, arms scaled with height."""
    x, y, z = p
    zf = z * FZ
    ax = abs(x)
    t = min(1.0, max(0.0, (z - 1.15) / 0.15))      # 0 below the waist, 1 at the shoulders
    upper = x * 0.9 if ax <= 0.19 else math.copysign(0.171 + (ax - 0.19) * FZ, x)
    lower = x * 0.97
    return Vector((lower + (upper - lower) * t, y * 0.95, zf))


class Mesher:
    """bmesh builder that records region, fixed swatch and bone weights per vertex."""

    def __init__(self, lod=0):
        self.lod = lod
        self.bm = bmesh.new()
        self.dl = self.bm.verts.layers.deform.verify()
        self.rl = self.bm.verts.layers.int.new("region")
        self.sl = self.bm.verts.layers.int.new("swatch")

    def vert(self, co, region, weights, swatch=None):
        v = self.bm.verts.new(co)
        v[self.rl] = region
        v[self.sl] = mb.SWATCHES.index(swatch) if swatch else 0
        for bone, w in weights.items():
            if w > 0:
                v[self.dl][BONE_INDEX[bone]] = w
        return v

    def tube(self, rings, n, region, ref=(1, 0, 0), swatch=None):
        """rings: [(centre, ra, rb, weights)], ra along `ref`, rb across. Closed with end caps."""
        ref = Vector(ref)
        cs = [Vector(c) for c, *_ in rings]
        vs = []
        for i, (c, ra, rb, w) in enumerate(rings):
            d = (cs[min(i + 1, len(cs) - 1)] - cs[max(i - 1, 0)]).normalized()
            u = (ref - d * ref.dot(d)).normalized()
            v = d.cross(u)
            ring = []
            for k in range(n):
                a = 2 * math.pi * (k + 0.5) / n
                ring.append(self.vert(cs[i] + u * (ra * math.cos(a)) + v * (rb * math.sin(a)), region, w, swatch))
            vs.append(ring)
        for r0, r1 in zip(vs, vs[1:]):
            for k in range(n):
                j = (k + 1) % n
                self.bm.faces.new((r0[k], r0[j], r1[j], r1[k]))
        self.bm.faces.new(list(reversed(vs[0])))
        self.bm.faces.new(vs[-1])

    def box(self, lo, hi, region, weights, swatch=None, wfun=None):
        """Axis box; `wfun(co)` may give per-corner weights instead of `weights`."""
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        pts = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
               (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        self.hexa(pts, region, weights, swatch, wfun)

    def hexa(self, pts, region, weights, swatch=None, wfun=None):
        v = [self.vert(p, region, wfun(p) if wfun else weights, swatch) for p in pts]
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.bm.faces.new([v[i] for i in f])

    def prism(self, outline, axis_lo, axis_hi, region, weights, swatch=None, plane="xy"):
        """Closed outline extruded: plane 'xy' outline (x, y) along z; 'xz' outline (x, z) along y; 'yz' along x."""
        def co(a, b, c):
            return {"xy": (a, b, c), "xz": (a, c, b), "yz": (c, a, b)}[plane]
        lo = [self.vert(co(a, b, axis_lo), region, weights, swatch) for a, b in outline]
        hi = [self.vert(co(a, b, axis_hi), region, weights, swatch) for a, b in outline]
        n = len(outline)
        self.bm.faces.new(list(reversed(lo)))
        self.bm.faces.new(hi)
        for i in range(n):
            j = (i + 1) % n
            self.bm.faces.new((lo[i], lo[j], hi[j], hi[i]))

    def finish(self, name, col, rig=None, female=False):
        bm = self.bm
        if female:
            for v in bm.verts:
                v.co = female_map(v.co)
        ngons = [f for f in bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        obj = bpy.data.objects.new(name, me)
        col.objects.link(obj)
        for b in BONE_NAMES:
            obj.vertex_groups.new(name=b)
        regions = [d.value for d in me.attributes["region"].data]
        swatches = [d.value for d in me.attributes["swatch"].data]
        reg = me.color_attributes.new("Region", "FLOAT_COLOR", "POINT")
        pre = me.color_attributes.new("Preview", "BYTE_COLOR", "POINT")
        for i, (r, s) in enumerate(zip(regions, swatches)):
            reg.data[i].color = (r / 255.0, s / 255.0, 0.0, 1.0)
            if r == FIXED:
                h = mb.COLOURS[mb.SWATCHES[s]]
                c = tuple(int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4))
            else:
                c = PREVIEW[r]
            pre.data[i].color_srgb = (*c, 1.0)
        me.color_attributes.active_color = pre
        me.color_attributes.render_color_index = me.color_attributes.find("Region")
        for p in me.polygons:
            p.use_smooth = False
        me.materials.append(visitor_material())
        if rig is not None:
            obj.parent = rig
            mod = obj.modifiers.new("Armature", "ARMATURE")
            mod.object = rig
        return obj


def visitor_material():
    """The one visitor material (design §5); in Unity it becomes Visitor.mat on Mogul/Visitor."""
    mat = bpy.data.materials.get("Visitor")
    if mat is None:
        mat = bpy.data.materials.new("Visitor")
    return mat


def collection(name, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(col)
    return col


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for d in (bpy.data.meshes, bpy.data.armatures, bpy.data.cameras):
        for m in list(d):
            d.remove(m)


def make_rig(sex, col):
    """One armature per proportion, same hierarchy and bone names (design §3)."""
    female = sex == "Female"
    arm = bpy.data.armatures.new(f"VisitorRig_{sex}")
    obj = bpy.data.objects.new(f"VisitorRig_{sex}", arm)
    col.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    for name, head, tail, parent in BONES:
        eb = arm.edit_bones.new(name)
        eb.head = female_map(head) if female else Vector(head)
        eb.tail = female_map(tail) if female else Vector(tail)
        eb.roll = 0.0
        if parent:
            eb.parent = arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.show_in_front = True
    return obj


def tris(objs):
    n = 0
    for o in objs:
        o.data.calc_loop_triangles()
        n += len(o.data.loop_triangles)
    return n


def review_render(items, path, cam_loc, cam_target, lens=50, resolution=(1600, 800), ortho=None):
    """Workbench render of mesh copies in the Preview colours. items: [(mesh object, (x, y, z) offset)]."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light = "STUDIO"
    sh.color_type = "VERTEX"
    sh.show_object_outline = True
    sh.show_cavity = False
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    world.color = (0.78, 0.84, 0.9)
    review = collection("Review")
    hidden = []
    for o in scene.objects:
        if not o.hide_render:
            o.hide_render = True
            hidden.append(o)
    for src, off in items:
        o = bpy.data.objects.new(src.name + "_review", src.data)
        o.location = off
        review.objects.link(o)
    cd = bpy.data.cameras.new("ReviewCam")
    cd.lens = lens
    if ortho:
        cd.type = "ORTHO"
        cd.ortho_scale = ortho
    cam = bpy.data.objects.new("ReviewCam", cd)
    review.objects.link(cam)
    cam.location = cam_loc
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for o in list(review.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(review)
    bpy.data.cameras.remove(cd)
    for o in hidden:
        o.hide_render = False
    return path


def args():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
