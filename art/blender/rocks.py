"""Boulders (4) and rock outcrops (2) for the base map, each with LOD0 and LOD1, at the look-and-feel §7.12 detail
level (game-art-detail-nature design D4).

Every rock is a set of faceted blocks: the convex hull of points on a noisy superellipsoid, cut by cleavage planes
(the same layouts and seeds as before). LOD0 adds two cuts per block, more points and a 3-6 cm bevel on the fracture
edges. Faces: snow on the upward faces (modelled standing snow; MogulRockDetail adds new snow on top), `strata`
bands along each rock's bedding plane (one random tilt per rock), `lichen` patches on 10-15 % of the side faces (the low end of the design range: the `lichen` swatch is bright),
rock and dark rock in patches. Built and exported by art/blender/nature/build_nature.py.
Budgets (mb.BUDGETS): boulder 800 / 240, outcrop 2,500 / 750.
"""
import copy
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.join(HERE, "nature")):
    if p not in sys.path:
        sys.path.insert(0, p)
import mogul_blender as mb  # noqa: E402
import nature_kit as nk  # noqa: E402

UP = Vector((0, 0, 1))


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


    def finer(self, rng):
        """LOD0's block: the same stone with two more cleavage cuts (from the block's own seed)."""
        extra = random.Random(int(self.seed.x * 1000) & 0xFFFFFFFF)
        c = copy.copy(self)
        c.cuts = list(self.cuts)
        for _ in range(2):
            n = _random_unit(extra)
            n.z *= 0.6
            c.cuts.append((n.normalized(), extra.uniform(0.7, 0.9)))
        return c


def _hull(bm, pts):
    verts = [bm.verts.new(p) for p in pts]
    res = bmesh.ops.convex_hull(bm, input=verts)
    loose = {v for v in res["geom_interior"] + res["geom_unused"] if isinstance(v, bmesh.types.BMVert)}
    bmesh.ops.delete(bm, geom=list(loose), context="VERTS")


def _tag(b, rng, patch_seed, snow_from, lichen, bedding):
    """Snow on upward faces, `lichen` on a share of the side faces (the most lichen-noisy, so they form patches),
    rock and dark rock in patches elsewhere; rock faces carry `strata` with its bands along the bedding plane."""
    bm = b.bm
    sides = []
    for f in bm.faces:
        f.normal_update()
        c = f.calc_center_median()
        n = noise.noise(c * 1.4 + patch_seed)
        if f.normal.z > snow_from + 0.12 * n:
            b.tags[f] = nk.SNOW
            continue
        b.tags[f] = ("rock-dark" if n > 0.0 or f.normal.z < -0.35 else "rock", "strata")
        if f.normal.z > -0.3:
            sides.append((noise.noise(c * 0.9 - patch_seed), f))
    sides.sort(key=lambda s: -s[0])
    area = sum(f.calc_area() for _, f in sides)
    covered = 0.0
    for _, f in sides:
        if covered >= lichen * area:
            break
        b.tags[f] = ("lichen", "strata")
        covered += f.calc_area()
    # strata: v across the bedding (bands parallel to the plane), u along the face within the plane
    t1 = bedding.orthogonal().normalized()
    for f in bm.faces:
        if b.tags[f][1] != "strata":
            continue
        u_axis = bedding.cross(f.normal)
        u_axis = u_axis.normalized() if u_axis.length > 0.2 else t1
        b.uv[f] = {v: (v.co.dot(u_axis), v.co.dot(bedding)) for v in f.verts}


def _bevel(bm, width):
    """3-6 cm bevels on the fracture edges (faces meeting at more than 30 degrees), so they catch the light."""
    edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(30)]
    if not edges:
        return
    try:
        bmesh.ops.bevel(bm, geom=edges, offset=width, offset_type="OFFSET", segments=1, profile=0.5,
                        affect="EDGES", clamp_overlap=True)
    except (RuntimeError, ValueError, TypeError) as exc:
        print(f"[mogul] rock bevel skipped: {exc}")


def _build(name, lod, blocks, counts, sink, lichen, seed, snow_from=0.5, scale=1.0):
    parent = nk.root(name)
    b = nk.Build()
    patch = Vector((seed * 0.37, seed * 0.11, 0))
    brng = random.Random(seed * 13)
    tilt = math.radians(brng.uniform(0, 25))
    turn = brng.uniform(0, 2 * math.pi)
    bedding = Vector((math.sin(tilt) * math.cos(turn), math.sin(tilt) * math.sin(turn), math.cos(tilt)))
    for i, block in enumerate(blocks):
        rng = random.Random(seed * 100 + i * 7 + lod)
        count = max(12, round(counts[i][lod] * (scale if lod == 0 else 1.0)))
        if lod == 0:
            block = block.finer(rng)
        _hull(b.bm, block.points(rng, count))
    if lod == 0:
        _bevel(b.bm, 0.03 + 0.03 * brng.random())
    bmesh.ops.translate(b.bm, verts=b.bm.verts, vec=(0, 0, -sink))
    _tag(b, brng, patch, snow_from, lichen, bedding)
    return b.write(f"{name}_LOD{lod}", parent)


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


def element(name):
    return "rock-" + name.split("_")[0].lower()


def build_all(spacing=9.0, y=-30.0):
    """Builds every rock with LOD0 and LOD1 in a row; LOD0 starts at 1.6 x the old point counts and is trimmed in
    steps of 15 % until it fits the §5 budget (mb.BUDGETS rock-boulder / rock-outcrop)."""
    names = [r[0] for r in ROCKS]
    nk.remove(names)
    out = []
    x = 0.0
    for name, layout, seed in ROCKS:
        blocks, counts, sink, lichen = layout(random.Random(seed))
        snow_from = 0.68 if name.startswith("Outcrop") else 0.5
        share = min(0.15, 0.05 + lichen)   # 10-15 % of the side faces: the lichen swatch is bright
        lods = []
        for lod in (0, 1):
            scale = 1.6
            while True:
                obj = _build(name, lod, blocks, counts, sink, share, seed, snow_from, scale)
                if mb.triangles(obj) <= mb.lod_budget(element(name), lod) or scale < 0.3:
                    break
                bpy.data.objects.remove(obj, do_unlink=True)
                scale *= 0.85
            lods.append(obj)
        width = max(o.dimensions.x for o in lods)
        x += width / 2
        bpy.data.objects[name].location = (x, y, 0)
        lods[1].location = (0, -8.0 if name.startswith("Outcrop") else -5.0, 0)
        x += width / 2 + spacing * 0.4
        out += lods
    return out


def report():
    return "\n\n".join(mb.triangle_report(r[0], element(r[0]))[0] for r in ROCKS)


def export_all():
    return [mb.export_fbx(r[0], "Nature", dark=True) for r in ROCKS]
