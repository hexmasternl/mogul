"""Shared building blocks of the detailed nature models (game-art-detail-nature design D1-D6; look-and-feel §7.12,
recipe §8): branch cards, snow strips on their upper side, bark tubes, and the write step that turns a build into a
finished, tagged mesh object.

A build collects faces with a (swatch, kind) tag each. Cards carry their own `Detail` coordinates (design D3: the
nature exception to the planar rule): u in metres along the card, v across the card into one stripe of the `needles`
cell (mb.NEEDLE_STRIPES), scaled so the needle drawing keeps its aspect. Bark tubes map the `strata` cell turned (its
bands run along the trunk) at half scale (1 m tile). Everything else keeps the planar Detail of mb.finish.
Shrub vertices get vertex colour B = 1 after the AO bake (the nature material sinks them with new snow, design D6).
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

ART = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if ART not in sys.path:
    sys.path.insert(0, ART)
import mogul_blender as mb  # noqa: E402

UP = Vector((0, 0, 1))
NEEDLE_TILE = 0.6                       # the `needles` cell's tile (m); a stripe is a third of it
STRATA_TILE = 2.0
BARK_SCALE = 2.0                        # bark: the strata cell at half scale (a 1 m tile)
SNOW = ("snow", "snow")


def root(name):
    obj = bpy.data.objects.get(name)
    if obj is None:
        obj = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(obj)
    return obj


def remove(names):
    """Deletes the roots called `names` with their children, and orphan meshes."""
    for o in list(bpy.data.objects):
        base = o.name.split("_LOD")[0]
        if o.name in names or base in names:
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


class Build:
    """Faces with tags, optional per-vertex Detail UVs (cards, bark) and the shrub face set."""

    def __init__(self, shrub=False):
        self.bm = bmesh.new()
        self.tags = {}
        self.uv = {}
        self.shrub = shrub

    def face(self, verts, tag, uvs=None, up=None, centre=None):
        f = self.bm.faces.new(verts)
        f.normal_update()
        if up is not None and f.normal.z * up < 0:
            f.normal_flip()
        if centre is not None and (f.calc_center_median() - centre).dot(f.normal) < 0:
            f.normal_flip()
        self.tags[f] = tag
        if uvs is not None:
            self.uv[f] = dict(zip(verts, uvs))
        return f

    # --- cards --------------------------------------------------------------------------------------------------

    def card(self, start, direction, length, width, droop=0.0, segs=3, stripe="needles", swatch="pine", roll=0.0,
             taper=True):
        """A branch card from `start` along `direction` (any length; tilted up or down as given), `segs` segments,
        bending down by `droop` m at the tip, `width` across, rolled by `roll` rad about its axis; faces point up.
        Returns the sections [(centre, side vector, half width)] for snow strips."""
        d = Vector(direction).normalized()
        side = UP.cross(d)
        side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
        up = d.cross(side).normalized() * -1.0
        if up.z < 0:
            up = -up
        side = side * math.cos(roll) + up * math.sin(roll)
        v0, v1 = (s * NEEDLE_TILE for s in mb.NEEDLE_STRIPES[stripe])
        v0, v1 = v0 + mb.NEEDLE_INSET * NEEDLE_TILE, v1 - mb.NEEDLE_INSET * NEEDLE_TILE
        scale = (v1 - v0) / max(width, 1e-3)          # metres of texture per metre of card (keeps the aspect)
        sections, pairs = [], []
        for i in range(segs + 1):
            t = i / segs
            c = start + d * length * t - UP * droop * t * t
            w = width * (0.45 + 0.55 * math.sin(math.pi * (0.15 + 0.75 * t))) if taper else width
            sections.append((c, side, w / 2))
            pairs.append((self.bm.verts.new(c + side * w / 2), self.bm.verts.new(c - side * w / 2), length * t * scale))
        for (l0, r0, u0), (l1, r1, u1) in zip(pairs, pairs[1:]):
            self.face((l0, r0, r1, l1), (swatch, "needles"), [(u0, v0), (u0, v1), (u1, v1), (u1, v0)], up=1)
        return sections

    def snow_strip(self, sections, lift=0.1, share=0.7, start=0.1, end=0.85, tag=SNOW):
        """A snow strip on the upper side of a card: a tent of 3 vertices per section from `start` to `end` of its
        length, `share` of its width, `lift` m above it."""
        n = len(sections) - 1
        picks = []
        for k in range(3 if n >= 2 else 2):
            t = start + (end - start) * k / (2 if n >= 2 else 1)
            x = t * n
            i = min(int(x), n - 1)
            f = x - i
            (c0, s0, w0), (c1, s1, w1) = sections[i], sections[i + 1]
            picks.append((c0.lerp(c1, f), s0.lerp(s1, f).normalized(), w0 + (w1 - w0) * f))
        rows = []
        for c, s, w in picks:
            ww = w * share
            rows.append((self.bm.verts.new(c + s * ww + UP * lift * 0.25), self.bm.verts.new(c + UP * lift),
                         self.bm.verts.new(c - s * ww + UP * lift * 0.25)))
        for (a0, b0, c0), (a1, b1, c1) in zip(rows, rows[1:]):
            self.face((a0, b0, b1, a1), tag, up=1)
            self.face((b0, c0, c1, b1), tag, up=1)

    # --- tubes --------------------------------------------------------------------------------------------------

    def tube(self, points, radii, sides, tag, snow_up=None, cap=False, bark=True):
        """A bent tube through `points`; side faces whose normal z exceeds `snow_up` are snow. With `bark`, faces
        of the strata kind map the cell turned (bands along the tube) at BARK_SCALE."""
        rings = []
        along = 0.0
        prev = None
        r_max = max(radii)
        around = max(1, round(2 * math.pi * r_max * BARK_SCALE / STRATA_TILE)) * STRATA_TILE
        for k, (p, r) in enumerate(zip(points, radii)):
            a = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
            ref = UP if abs(a.z) < 0.9 else Vector((1, 0, 0))
            u = a.cross(ref).normalized()
            v = a.cross(u).normalized()
            if prev is not None:
                along += (p - prev).length
            prev = p
            ring = [self.bm.verts.new(p + (u * math.cos(2 * math.pi * i / sides) + v * math.sin(2 * math.pi * i / sides))
                                      * max(r, 1e-4)) for i in range(sides)]
            rings.append((ring, along * BARK_SCALE, p))
        for (r0, a0, p0), (r1, a1, p1) in zip(rings, rings[1:]):
            centre = (p0 + p1) / 2
            for i in range(sides):
                j = (i + 1) % sides
                verts = (r0[i], r0[j], r1[j], r1[i])
                f = self.bm.faces.new(verts)
                f.normal_update()
                if (f.calc_center_median() - centre).dot(f.normal) < 0:
                    f.normal_flip()
                t = SNOW if snow_up is not None and f.normal.z > snow_up else tag
                self.tags[f] = t
                if bark and t[1] == "strata":
                    vi, vj = around * i / sides, around * (i + 1) / sides
                    self.uv[f] = {r0[i]: (a0, vi), r0[j]: (a0, vj), r1[j]: (a1, vj), r1[i]: (a1, vi)}
        if cap:
            ring, _, p = rings[-1]
            self.face(ring, cap if isinstance(cap, tuple) else tag, centre=p - (points[-1] - points[-2]).normalized())
        return rings

    # --- write --------------------------------------------------------------------------------------------------

    def write(self, name, parent):
        """The finished mesh object `name` under `parent`: tags, UV0, planar Detail with the card and bark
        overrides, the AO colour. Returns the object."""
        bm = self.bm
        bm.verts.index_update()
        bm.faces.index_update()
        tags = [self.tags[f] for f in bm.faces]
        overrides = {f.index: {v.index: uv for v, uv in m.items()} for f, m in self.uv.items() if f.is_valid}
        shrub = self.shrub
        me = bpy.data.meshes.new(name)
        bm.normal_update()
        bm.to_mesh(me)
        bm.free()
        obj = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = parent
        mb.finish(obj, tags=tags)
        uv1 = me.uv_layers[mb.DETAIL_UV]
        for poly in me.polygons:
            m = overrides.get(poly.index)
            if not m:
                continue
            for li in poly.loop_indices:
                uv = m.get(me.loops[li].vertex_index)
                if uv is not None:
                    uv1.data[li].uv = uv
        obj["mogul_shrub"] = 1 if shrub else 0
        return obj


def shrub_mask(obj):
    """Vertex colour B = 1 on every corner of a shrub (after the AO bake, which writes R only)."""
    if not obj.get("mogul_shrub"):
        return
    ao = obj.data.color_attributes[mb.AO_COLOUR]
    for d in ao.data:
        c = d.color
        d.color = (c[0], c[1], 1.0, 1.0)


def bake(objs, samples=32):
    """AO bake (§8.4) of each finished LOD object, then the shrub mask."""
    for o in objs:
        mb.bake_ao(o, ground=True, samples=samples)
        shrub_mask(o)


def light_stage():
    """A plain sun and sky for headless renders (the impostor tiles), removing the factory scene's objects."""
    for name in ("Cube", "Light", "Camera"):
        o = bpy.data.objects.get(name)
        if o is not None:
            bpy.data.objects.remove(o, do_unlink=True)
    scene = bpy.context.scene
    sun = bpy.data.objects.get("NatureSun")
    if sun is None:
        sun = bpy.data.objects.new("NatureSun", bpy.data.lights.new("NatureSun", "SUN"))
        scene.collection.objects.link(sun)
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(-35))
    world = scene.world or bpy.data.worlds.new("NatureWorld")
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.52, 0.68, 0.92, 1)
    bg.inputs[1].default_value = 0.6
    return sun
