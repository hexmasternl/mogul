"""Shared helpers for the visitor characters (assets-visitor-characters design §3, §5, §7).

Frame (Blender): 1 unit = 1 m, Z up, the figure FACES -Y, its left side is +X, pivot between the feet on the ground.
Rest pose is a T-pose. Everything is modelled at MALE proportions (1.80 m) and the female versions go through
`female_map`, which is also applied to the female rig's joints, so both proportions share one bone hierarchy.

Per vertex (design §5):
- int attribute "region" (0 Jacket, 1 Trousers, 2 Headwear, 3 Accent, 4 Equipment, 5 Skin, 6 Hair, 7 fixed colour)
  and int attribute "swatch" (MogulPalette index of a fixed-colour part, else 0);
- float attribute "gloss" (0 matte fabric, skin and hair; GLOSS_PLASTIC boots and plastics; GLOSS_SHINY helmet
  shells, lenses and ski and board tops; game-art-detail-visitors D3);
- colour attribute "Region" (FLOAT_COLOR, point domain): R = region / 255, G = swatch / 255, B = gloss. This is the
  one the game reads (export it linear, task 4.1); Mogul/Visitor uses B as smoothness for the main-light specular;
- colour attribute "Preview" (BYTE_COLOR): neutral review colours per region, only for renders.
Skinning: vertex groups named after the rig's bones, at most 4 weights (LOD0), 2 (LOD1) and 1 (LOD2) per vertex
(Mesher.vert keeps the largest and renormalises).
Shading (D4): fabric, skin and hair faces are smooth; fixed parts and equipment flat with sharp edges (BMFace.smooth,
exported as split normals).

Parts (game-art-detail-visitors 1.2, look-and-feel §8.8): `tube` takes elliptical rings with any (offset) centre and a
ring `phase`; `Profile` is a vertical tube's ring list that can be resampled for quilting (`quilted`) and sampled on
its own facets (`point`), so `band` and `panel` lay parts on a tube at the tube's own vertex angles (yoke, zip,
pockets, and the staff marks of game-art-detail-staff); `shell` is a thick open or closed curved slab (hood, goggles,
sunglasses, collar, straps); lofts for boots, skis and boards are tubes along Y or X with a 4-sided rectangle section
(`rect`). Angles θ are measured from the front (-Y) towards the figure's left (+X): 0 front, 90 left, 180 back.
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
GLOSS_MATTE, GLOSS_SOFT, GLOSS_PLASTIC, GLOSS_SHINY = 0.0, 0.25, 0.5, 1.0
SMOOTH_REGIONS = (JACKET, TROUSERS, HEADWEAR, ACCENT, SKIN, HAIR)
MAX_WEIGHTS = (4, 2, 1)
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


def rect(w, t):
    """Half-width and half-thickness of a 4-sided tube ring (phase 0.5) that has a w x t rectangle section."""
    return w * math.sqrt(2.0), t * math.sqrt(2.0)


def theta_of(k, n, phase=0.5):
    """Angle from the front of vertex k of an n-sided vertical tube (tube: t = 2π(k+phase)/n from +X towards +Y)."""
    return (math.degrees(2 * math.pi * (k + phase) / n) + 90.0) % 360.0


def ellipse(c, a, b, th):
    """Point on a vertical ellipse around centre c at angle θ (degrees from the front)."""
    r = math.radians(th)
    return Vector((c[0] + a * math.sin(r), c[1] - b * math.cos(r), c[2]))


class Profile:
    """A vertical tube's rings [(z, a, b, y offset)] (a across X, b front to back), sides n, phase as in Mesher.tube.

    `at(z)` interpolates a ring; `point(z, θ, proud)` lies on the tube's own facets (the chord between the two
    neighbouring vertices, not the ideal ellipse) pushed `proud` outwards, so bands and panels follow the facets."""

    def __init__(self, rings, n, x=0.0, phase=0.5):
        self.rings, self.n, self.x, self.phase = sorted(rings), n, x, phase

    def at(self, z):
        r = self.rings
        if z <= r[0][0]:
            return r[0]
        for r0, r1 in zip(r, r[1:]):
            if z <= r1[0]:
                t = (z - r0[0]) / max(1e-9, r1[0] - r0[0])
                return tuple(p + (q - p) * t for p, q in zip(r0, r1))
        return r[-1]

    def angles(self):
        return sorted(theta_of(k, self.n, self.phase) for k in range(self.n))

    def point(self, z, th, proud=0.0):
        _, a, b, yo = self.at(z)
        c = (self.x, yo, z)
        th %= 360.0
        angs = self.angles()
        lo = max((t for t in angs if t <= th), default=angs[-1] - 360.0)
        hi = min((t for t in angs if t > th), default=angs[0] + 360.0)
        p0, p1 = ellipse(c, a, b, lo), ellipse(c, a, b, hi)
        f = (th - lo) / (hi - lo)
        p = p0.lerp(p1, f)
        d = p1 - p0
        nrm = Vector((-d.y, d.x, 0.0)).normalized()      # outward for a ring walked front -> left -> back
        if nrm.dot(p - Vector(c)) < 0:
            nrm = -nrm
        return p + nrm * proud

    def quilted(self, step=0.07, proud_a=0.014, proud_b=0.012, z0=None, z1=None):
        """Down quilting: the profile resampled every `step` with every second ring proud (the chambers)."""
        z0 = self.rings[0][0] if z0 is None else z0
        z1 = self.rings[-1][0] if z1 is None else z1
        k = max(1, round((z1 - z0) / step))
        out = []
        for i in range(k + 1):
            z = z0 + (z1 - z0) * i / k
            _, a, b, yo = self.at(z)
            if i % 2 == 1:
                a, b = a + proud_a, b + proud_b
            out.append((z, a, b, yo))
        rest = [r for r in self.rings if r[0] > z1 + 1e-6]
        return Profile(out + rest, self.n, self.x, self.phase)

    def scaled(self, fa=1.0, fb=1.0, add=0.0):
        return Profile([(z, a * fa + add, b * fb + add, yo) for z, a, b, yo in self.rings], self.n, self.x, self.phase)


class Mesher:
    """bmesh builder that records region, fixed swatch, gloss and bone weights per vertex.

    `xf`, when set, maps every new vertex (gear built in a local frame and placed by a transform)."""

    def __init__(self, lod=0):
        self.lod = lod
        self.bm = bmesh.new()
        self.dl = self.bm.verts.layers.deform.verify()
        self.rl = self.bm.verts.layers.int.new("region")
        self.sl = self.bm.verts.layers.int.new("swatch")
        self.gl = self.bm.verts.layers.float.new("gloss")
        self.xf = None
        self.profiles = {}          # named Profiles of the figure (jacket, legs) for parts laid on them later

    def vert(self, co, region, weights, swatch=None, gloss=0.0):
        co = Vector(co)
        v = self.bm.verts.new(self.xf(co) if self.xf else co)
        v[self.rl] = region
        v[self.sl] = mb.SWATCHES.index(swatch) if swatch else 0
        v[self.gl] = gloss
        top = sorted(((w, b) for b, w in weights.items() if w > 0), reverse=True)[:MAX_WEIGHTS[min(self.lod, 2)]]
        total = sum(w for w, _ in top) or 1.0
        for w, bone in top:
            v[self.dl][BONE_INDEX[bone]] = w / total
        return v

    def face(self, verts, smooth):
        f = self.bm.faces.new(verts)
        f.smooth = smooth
        return f

    def _smooth(self, region, smooth):
        return region in SMOOTH_REGIONS if smooth is None else smooth

    def tube(self, rings, n, region, ref=(1, 0, 0), swatch=None, gloss=0.0, smooth=None, caps=True, phase=0.5,
             warp=None):
        """rings: [(centre, ra, rb, weights)], ra along `ref`, rb across; elliptical, any centre. Closed with end caps
        unless caps=False (or a (first, last) pair). `warp(ring index, θ-free vertex index k, co)` may move a vertex (a tilted helmet rim)."""
        ref = Vector(ref)
        sm = self._smooth(region, smooth)
        cs = [Vector(c) for c, *_ in rings]
        vs = []
        for i, (c, ra, rb, w) in enumerate(rings):
            d = (cs[min(i + 1, len(cs) - 1)] - cs[max(i - 1, 0)]).normalized()
            u = (ref - d * ref.dot(d)).normalized()
            v = d.cross(u)
            ring = []
            for k in range(n):
                a = 2 * math.pi * (k + phase) / n
                co = cs[i] + u * (ra * math.cos(a)) + v * (rb * math.sin(a))
                if warp:
                    co = warp(i, k, co)
                ring.append(self.vert(co, region, w, swatch, gloss))
            vs.append(ring)
        for r0, r1 in zip(vs, vs[1:]):
            for k in range(n):
                j = (k + 1) % n
                self.face((r0[k], r0[j], r1[j], r1[k]), sm)
        c0, c1 = caps if isinstance(caps, tuple) else (caps, caps)
        if c0:
            self.face(list(reversed(vs[0])), False)
        if c1:
            self.face(vs[-1], False)
        return vs

    def profile_tube(self, prof, region, wfun, swatch=None, gloss=0.0, smooth=None, caps=True):
        """A vertical tube from a Profile; wfun(z) gives the weights per ring."""
        rings = [((prof.x, yo, z), a, b, wfun(z)) for z, a, b, yo in prof.rings]
        return self.tube(rings, prof.n, region, swatch=swatch, gloss=gloss, smooth=smooth, caps=caps,
                         phase=prof.phase)

    def panel(self, prof, z0, z1, th0, th1, region, wfun, proud=0.004, thick=0.005, swatch=None, gloss=0.0,
              smooth=None):
        """A part laid on a Profile's facets from z0 to z1 and θ0 to θ1 (θ1 - θ0 = 360 for a band all round): its
        outer face `proud` out, its edges going in to proud - thick. Vertices at the tube's own angles and ring
        heights inside the range, so it never cuts through the facets. wfun(z) gives the weights."""
        full = th1 - th0 >= 360.0 - 1e-6
        zs = [z0] + [r[0] for r in prof.rings if z0 + 1e-4 < r[0] < z1 - 1e-4] + [z1]
        base = prof.angles()
        ths = [th0] + sorted(t + 360.0 * m for t in base for m in (-1, 0, 1) if th0 + 1e-3 < t + 360.0 * m < th1 - 1e-3)
        if not full:
            ths.append(th1)
        sm = self._smooth(region, smooth)
        out = [[self.vert(prof.point(z, t, proud), region, wfun(z), swatch, gloss) for t in ths] for z in zs]
        inn = [[self.vert(prof.point(z, t, proud - thick), region, wfun(z), swatch, gloss) for t in ths] for z in zs]
        m = len(ths)
        cols = range(m) if full else range(m - 1)
        for i in range(len(zs) - 1):
            for k in cols:
                j = (k + 1) % m
                self.face((out[i][k], out[i][j], out[i + 1][j], out[i + 1][k]), sm)
        for k in cols:                                   # bottom and top rims
            j = (k + 1) % m
            self.face((inn[0][k], inn[0][j], out[0][j], out[0][k]), False)
            self.face((out[-1][k], out[-1][j], inn[-1][j], inn[-1][k]), False)
        if not full:                                     # side walls
            for i in range(len(zs) - 1):
                self.face((inn[i][0], out[i][0], out[i + 1][0], inn[i + 1][0]), False)
                self.face((out[i][-1], inn[i][-1], inn[i + 1][-1], out[i + 1][-1]), False)
        return out

    def band(self, prof, z0, z1, region, wfun, proud=0.004, thick=0.005, **kw):
        """A band all round a Profile (shoulder yoke, waist stripe) at the tube's own vertex angles."""
        return self.panel(prof, z0, z1, 0.0, 360.0, region, wfun, proud, thick, **kw)

    def shell(self, rings, th0, th1, steps, thick, region, wfun, swatch=None, gloss=0.0, smooth=None, inner=True):
        """A thick curved slab: rings [(z, a, b, y offset[, θ0, θ1])] (outer ellipse; the inner one is `thick`
        smaller) swept from θ0 to θ1 (degrees from the front, per ring when given) in `steps`. θ1 - θ0 = 360 closes
        it (a collar). inner=False leaves out the inner face (on parts lying on the body)."""
        sm = self._smooth(region, smooth)
        full = th1 - th0 >= 360.0 - 1e-6
        cnt = steps if full else steps + 1
        outer, inn = [], []
        for r in rings:
            z, a, b, yo = r[:4]
            t0, t1 = (r[4], r[5]) if len(r) > 5 else (th0, th1)
            ts = [t0 + (t1 - t0) * i / steps for i in range(cnt)]
            outer.append([self.vert(ellipse((0, yo, z), a, b, t), region, wfun(z), swatch, gloss) for t in ts])
            inn.append([self.vert(ellipse((0, yo, z), max(0.002, a - thick), max(0.002, b - thick), t), region,
                                  wfun(z), swatch, gloss) for t in ts])
        cols = range(cnt) if full else range(cnt - 1)
        for i in range(len(rings) - 1):
            for k in cols:
                j = (k + 1) % cnt
                self.face((outer[i][k], outer[i][j], outer[i + 1][j], outer[i + 1][k]), sm)
                if inner:
                    self.face((inn[i][j], inn[i][k], inn[i + 1][k], inn[i + 1][j]), sm)
        for k in cols:
            j = (k + 1) % cnt
            self.face((inn[0][k], inn[0][j], outer[0][j], outer[0][k]), False)
            self.face((outer[-1][k], outer[-1][j], inn[-1][j], inn[-1][k]), False)
        if not full:
            for i in range(len(rings) - 1):
                self.face((inn[i][0], outer[i][0], outer[i + 1][0], inn[i + 1][0]), False)
                self.face((outer[i][-1], inn[i][-1], inn[i + 1][-1], outer[i + 1][-1]), False)

    def box(self, lo, hi, region, weights, swatch=None, wfun=None, gloss=0.0):
        """Axis box; `wfun(co)` may give per-corner weights instead of `weights`."""
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        pts = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
               (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        self.hexa(pts, region, weights, swatch, wfun, gloss)

    def hexa(self, pts, region, weights, swatch=None, wfun=None, gloss=0.0, smooth=False):
        v = [self.vert(p, region, wfun(p) if wfun else weights, swatch, gloss) for p in pts]
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.face([v[i] for i in f], smooth)

    def prism(self, outline, axis_lo, axis_hi, region, weights, swatch=None, plane="xy", gloss=0.0):
        """Closed outline extruded: plane 'xy' outline (x, y) along z; 'xz' outline (x, z) along y; 'yz' along x."""
        def co(a, b, c):
            return {"xy": (a, b, c), "xz": (a, c, b), "yz": (c, a, b)}[plane]
        lo = [self.vert(co(a, b, axis_lo), region, weights, swatch, gloss) for a, b in outline]
        hi = [self.vert(co(a, b, axis_hi), region, weights, swatch, gloss) for a, b in outline]
        n = len(outline)
        self.face(list(reversed(lo)), False)
        self.face(hi, False)
        for i in range(n):
            j = (i + 1) % n
            self.face((lo[i], lo[j], hi[j], hi[i]), False)

    def finish(self, name, col, rig=None, female=False):
        bm = self.bm
        if female:
            for v in bm.verts:
                v.co = female_map(v.co)
        ngons = [f for f in bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        # Flat faces keep their own vertices (sharp edges); smooth faces share theirs within a part.
        smooth = [f.smooth for f in bm.faces]
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        obj = bpy.data.objects.new(name, me)
        col.objects.link(obj)
        for b in BONE_NAMES:
            obj.vertex_groups.new(name=b)
        regions = [d.value for d in me.attributes["region"].data]
        swatches = [d.value for d in me.attributes["swatch"].data]
        gloss = [d.value for d in me.attributes["gloss"].data]
        reg = me.color_attributes.new("Region", "FLOAT_COLOR", "POINT")
        pre = me.color_attributes.new("Preview", "BYTE_COLOR", "POINT")
        for i, (r, s, g) in enumerate(zip(regions, swatches, gloss)):
            reg.data[i].color = (r / 255.0, s / 255.0, g, 1.0)
            if r == FIXED:
                h = mb.COLOURS[mb.SWATCHES[s]]
                c = tuple(int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4))
            else:
                c = PREVIEW[r]
            pre.data[i].color_srgb = (*c, 1.0)
        me.color_attributes.active_color = pre
        me.color_attributes.render_color_index = me.color_attributes.find("Region")
        for p, sm in zip(me.polygons, smooth):
            p.use_smooth = sm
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
