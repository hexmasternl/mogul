"""Boulders (4) and rock outcrops (2) for the base map, each with LOD0 and LOD1.

Run inside Blender: import this module, then build_all(); export_all() writes the FBX files to
game/Assets/Mogul/Content/Models/Nature/ (rocks are terrain tree prototypes like the trees).
Every rock is a set of faceted blocks: the convex hull of points on a noisy superellipsoid, cut by a few
cleavage planes. Snow lies on the upward faces, rock and dark rock in patches on the sides.
Budgets (design section 13): boulder <= 400 / 120 tris, outcrop <= 1,500 / 400.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector, noise

import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
UP = Vector((0, 0, 1))


def _root(name):
    root = bpy.data.objects.get(name)
    if root is None:
        root = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(root)
    return root


def _random_unit(rng):
    while True:
        v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        if 0.05 < v.length <= 1.0:
            return v.normalized()


class Block:
    """One faceted stone: centre, half-size per axis, blockiness, spin, cleavage cuts and a noise seed."""

    def __init__(self, rng, centre, size, blocky, cuts, tilt=0.0):
        self.centre = Vector(centre)
        self.size = Vector(size)
        self.blocky = blocky
        self.spin = rng.uniform(0, 2 * math.pi)
        self.tilt = Vector((rng.uniform(-tilt, tilt), rng.uniform(-tilt, tilt), 0))
        self.seed = Vector((rng.uniform(-500, 500), rng.uniform(-500, 500), rng.uniform(-500, 500)))
        # Cleavage planes: a direction (mostly sideways or up) and how far in from the surface it cuts.
        self.cuts = []
        for _ in range(cuts):
            n = _random_unit(rng)
            n.z *= 0.6
            self.cuts.append((n.normalized(), rng.uniform(0.6, 0.85)))

    def points(self, rng, count):
        pts = []
        p = self.blocky
        for _ in range(count):
            d = _random_unit(rng)
            # Superellipsoid radius in direction d: p = 2 is a sphere, larger p is boxier.
            r = (abs(d.x) ** p + abs(d.y) ** p + abs(d.z) ** p) ** (-1.0 / p)
            bump = 1.0 + 0.18 * noise.noise(d * 1.7 + self.seed) + 0.06 * noise.noise(d * 4.5 + self.seed)
            v = Vector((d.x * self.size.x, d.y * self.size.y, d.z * self.size.z)) * r * bump
            for n, depth in self.cuts:
                limit = depth * (abs(n.x) * self.size.x + abs(n.y) * self.size.y + abs(n.z) * self.size.z)
                over = v.dot(n) - limit
                if over > 0:
                    v -= n * over
            pts.append(v)
        c, s = math.cos(self.spin), math.sin(self.spin)
        out = []
        for v in pts:
            v = Vector((v.x * c - v.y * s, v.x * s + v.y * c, v.z))
            v.x += self.tilt.x * v.z
            v.y += self.tilt.y * v.z
            out.append(v + self.centre)
        return out


def _hull(bm, tags, pts, patch_seed, snow_from=0.5, lichen=0.0):
    verts = [bm.verts.new(p) for p in pts]
    res = bmesh.ops.convex_hull(bm, input=verts)
    loose = {v for v in res["geom_interior"] + res["geom_unused"] if isinstance(v, bmesh.types.BMVert)}
    bmesh.ops.delete(bm, geom=list(loose), context="VERTS")
    faces = [f for f in res["geom"] if isinstance(f, bmesh.types.BMFace) and f.is_valid]
    for f in faces:
        f.normal_update()
        c = f.calc_center_median()
        n = noise.noise(c * 1.4 + patch_seed)
        if f.normal.z > snow_from + 0.12 * n:
            tags[f] = "snow"
        elif lichen > 0 and noise.noise(c * 3.1 - patch_seed) > 0.7 - 2 * lichen and f.normal.z > -0.2:
            tags[f] = "lichen"
        else:
            tags[f] = "rock-dark" if n > 0.0 or f.normal.z < -0.35 else "rock"


def _build(name, lod, blocks, counts, sink, lichen, seed, snow_from=0.5):
    root = _root(name)
    bm, tags = bmesh.new(), {}
    patch = Vector((seed * 0.37, seed * 0.11, 0))
    for i, block in enumerate(blocks):
        rng = random.Random(seed * 100 + i * 7 + lod)
        _hull(bm, tags, block.points(rng, counts[i][lod]), patch, snow_from=snow_from, lichen=lichen)
    bmesh.ops.translate(bm, verts=bm.verts, vec=(0, 0, -sink))
    me = bpy.data.meshes.new(f"{name}_LOD{lod}")
    swatches = [tags[f] for f in bm.faces]
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(me.name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = root
    for swatch in set(swatches):
        mb.paint(obj, swatch, faces={k for k, s in enumerate(swatches) if s == swatch})
    return obj


# ---------------------------------------------------------------------------------------------------------
# The set. Each layout returns (blocks, point counts per block for LOD0/LOD1, sink depth, lichen share).


def boulder_round(rng):
    """Rounded granite boulder, about 2.2 m."""
    return [Block(rng, (0, 0, 0.95), (1.25, 1.0, 0.95), 2.2, 3)], [(480, 72)], 0.25, 0.12


def boulder_block(rng):
    """Angular split block, about 1.7 m, with a sharp cleaved face."""
    return [Block(rng, (0, 0, 0.8), (1.0, 0.8, 0.85), 4.0, 5, tilt=0.12)], [(500, 70)], 0.2, 0.08


def boulder_slab(rng):
    """Flat, tilted slab, 3 m across and under 1 m high."""
    return [Block(rng, (0, 0, 0.42), (1.6, 1.1, 0.45), 3.0, 4, tilt=0.25)], [(500, 70)], 0.15, 0.1


def boulder_cluster(rng):
    """One big stone with two smaller ones leaning on it."""
    blocks = [
        Block(rng, (0, 0, 0.75), (0.95, 0.8, 0.75), 2.6, 3),
        Block(rng, (1.05, 0.45, 0.4), (0.55, 0.45, 0.42), 3.0, 3, tilt=0.2),
        Block(rng, (-0.55, -0.95, 0.3), (0.42, 0.35, 0.3), 2.4, 2),
    ]
    return blocks, [(110, 24), (70, 14), (50, 10)], 0.15, 0.1


def outcrop_crag(rng):
    """A tall, jagged crag of standing blocks, about 7 m high."""
    blocks = []
    for k in range(5):
        h = rng.uniform(2.2, 3.6) * (1.0 if k else 1.0)
        a = 2 * math.pi * k / 5 + rng.uniform(-0.3, 0.3)
        d = 0.0 if k == 0 else rng.uniform(1.6, 2.6)
        blocks.append(Block(rng, (math.cos(a) * d, math.sin(a) * d, h * (0.8 if k else 1.05)),
                            (rng.uniform(1.1, 1.6), rng.uniform(1.0, 1.4), h * (1.0 if k else 1.25)), 3.2, 4, tilt=0.15))
    return blocks, [(300, 40)] * 5, 0.9, 0.05


def outcrop_ledge(rng):
    """A layered ledge: tilted slabs stacked in steps, about 12 m wide and 4 m high."""
    blocks = []
    dip = rng.uniform(-0.15, 0.15)
    for k in range(6):
        row, col = divmod(k, 3)
        x = (col - 1) * 3.6 + rng.uniform(-0.5, 0.5)
        y = row * 1.8 + rng.uniform(-0.3, 0.3)
        z = 0.6 + row * 1.25 + col * dip * 3
        blocks.append(Block(rng, (x, y, z), (rng.uniform(2.0, 2.6), rng.uniform(1.3, 1.7), rng.uniform(0.5, 0.7)),
                            7.0, 4, tilt=0.12))
    return blocks, [(240, 34)] * 6, 0.7, 0.05


ROCKS = [
    # name, layout, seed
    ("Boulder_A", boulder_round, 11),
    ("Boulder_B", boulder_block, 22),
    ("Boulder_C", boulder_slab, 33),
    ("Boulder_D", boulder_cluster, 44),
    ("Outcrop_A", outcrop_crag, 55),
    ("Outcrop_B", outcrop_ledge, 66),
]

BUDGETS = {"Boulder": (400, 120), "Outcrop": (1500, 400)}


def build_all(spacing=9.0, y=-30.0):
    """Builds every rock with LOD0 and LOD1 in a row in front of the trees; LOD1 stands 6 m behind LOD0."""
    names = [r[0] for r in ROCKS]
    for o in list(bpy.data.objects):
        if o.name in names or o.name.split("_LOD")[0] in names:
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)
    report = []
    x = 0.0
    for name, layout, seed in ROCKS:
        blocks, counts, sink, lichen = layout(random.Random(seed))
        snow_from = 0.68 if name.startswith("Outcrop") else 0.5
        lods = [_build(name, lod, blocks, counts, sink, lichen, seed, snow_from) for lod in (0, 1)]
        width = max(o.dimensions.x for o in lods)
        x += width / 2
        bpy.data.objects[name].location = (x, y, 0)
        lods[1].location = (0, -8.0 if name.startswith("Outcrop") else -5.0, 0)
        x += width / 2 + spacing * 0.4
        tris = [mb.triangles(o) for o in lods]
        budget = BUDGETS[name.split("_")[0]]
        size = [round(d, 2) for d in lods[0].dimensions]
        report.append((name, tris, size, "ok" if tris[0] <= budget[0] and tris[1] <= budget[1] else "OVER"))
    return report


def export_all():
    return [mb.export_fbx(r[0], "Nature") for r in ROCKS]
