"""Props of the shared detail kit (look-and-feel §8.7), reached as `detail_kit.props`.

Each prop is built in its own frame (foot at the origin, its front towards -Y, its back against y = 0 for wall
props) and placed at `loc` turned by `rot` radians about Z. Props are LOD0 only: with `lod` > 0 they add nothing.
Measures (§8.7): ski rack 1.1 m high with skis 1.65 m; bench seat 0.43 m high, 1.5 m long; firewood stack
1.15 m high under a board roof; wheelie bins 0.6 x 0.7 x 1.0 m; door mat 0.8 x 0.5 m; flower box 22 cm high and
22 cm deep on two brackets with six fir sprigs (squashed octahedra, 16-22 cm).
"""
import math
import random

import bmesh
from mathutils import Matrix, Vector

import detail_kit as dk

DARK = ("timber-dark", "plain")
SKI_COLOURS = ("signal-red", "lift-yellow", "rental-blue", "turquoise", "graphite", "lime", "snow")


def _placed(bm, loc, rot, build):
    """Runs build() and moves the verts and faces it added to `loc`, turned by `rot` about Z."""
    n0, f0 = len(bm.verts), len(bm.faces)
    result = build()
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    verts = [bm.verts[i] for i in range(n0, len(bm.verts))]
    if rot:
        bmesh.ops.rotate(bm, verts=verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rot, 3, "Z"))
    bmesh.ops.translate(bm, verts=verts, vec=Vector(loc))
    faces = [bm.faces[i] for i in range(f0, len(bm.faces))]
    for f in faces:
        f.normal_update()
    return faces if result is None else (faces, result)


def ski_rack(bm, loc=(0, 0, 0), rot=0.0, pairs=3, pole_pairs=2, skis=True, seed=0, lod=0):
    """A 1.6 m wooden rack, 1.1 m high, against a wall, with `pairs` pairs of 1.65 m skis and `pole_pairs` pairs of
    1.2 m poles leaning on its top rail."""
    if lod > 0:
        return []
    rng = random.Random(seed)

    def build():
        length, h, y = 1.6, 1.1, -0.12
        for x in (-length / 2, length / 2 - 0.08):
            dk.cbox(bm, (x, y - 0.04, 0), (x + 0.08, y + 0.04, h), DARK, c=0.012)
        dk.cbox(bm, (-length / 2, y - 0.05, h - 0.08), (length / 2, y + 0.05, h), DARK, c=0.012)
        dk.cbox(bm, (-length / 2, y - 0.25, 0.30), (length / 2, y - 0.17, 0.36), DARK, c=0.01)
        dk.beam(bm, (-length / 2 + 0.04, y - 0.21, 0.0), (-length / 2 + 0.04, y - 0.21, 0.30), 0.05, 0.05, DARK)
        dk.beam(bm, (length / 2 - 0.04, y - 0.21, 0.0), (length / 2 - 0.04, y - 0.21, 0.30), 0.05, 0.05, DARK)
        if not skis:
            return
        foot_y, ski_len = -0.40, 1.65
        slots = pairs + pole_pairs
        for i in range(slots):
            x = -length / 2 + 0.22 + i * (length - 0.44) / max(1, slots - 1)
            top = Vector((x, y - 0.06, h - 0.02))
            if i < pairs:
                colour = (rng.choice(SKI_COLOURS), "plain")
                for dx in (-0.045, 0.045):
                    foot = Vector((x + dx, foot_y, 0.0))
                    d = (top + Vector((dx, 0, 0)) - foot).normalized()
                    dk.beam(bm, foot, foot + d * ski_len, 0.08, 0.018, colour, up=(0, -1, 0))
            else:
                for dx in (-0.02, 0.02):
                    foot = Vector((x + dx, foot_y + 0.05, 0.0))
                    d = (top + Vector((dx, 0, 0)) - foot).normalized()
                    dk.tube(bm, [foot, foot + d * 1.2], 0.009, ("steel", "metal"), sides=5)
                    dk.tube(bm, [foot + d * 0.09, foot + d * 0.10], 0.048, ("rubber", "plain"), sides=8)

    return _placed(bm, loc, rot, build)


def bench(bm, loc=(0, 0, 0), rot=0.0, length=1.5, lod=0):
    """A wooden bench, seat 0.43 m high and 0.4 m deep, with a backrest to 0.85 m, its back at y = 0."""
    if lod > 0:
        return []

    def build():
        seat_t = 0.04
        for x in (-length / 2 + 0.1, length / 2 - 0.16):
            dk.cbox(bm, (x, -0.40, 0), (x + 0.06, -0.34, 0.43 - seat_t), DARK, c=0.01)
            dk.cbox(bm, (x, -0.08, 0), (x + 0.06, -0.02, 0.85), DARK, c=0.01)
            dk.cbox(bm, (x, -0.40, 0.30), (x + 0.06, -0.02, 0.35), DARK, c=0.008)
        for k in range(3):
            y0 = -0.40 + k * 0.125
            dk.cbox(bm, (-length / 2, y0, 0.43 - seat_t), (length / 2, y0 + 0.11, 0.43), ("timber", "planks_h"), c=0.01)
        for z in (0.55, 0.72):
            dk.cbox(bm, (-length / 2, -0.06, z), (length / 2, -0.03, z + 0.11), ("timber", "planks_h"), c=0.008)

    return _placed(bm, loc, rot, build)


def sledge(bm, loc=(0, 0, 0), rot=0.0, lean=True, lod=0):
    """A wooden sledge, 1.0 x 0.42 m and 0.3 m high; leaning up against the wall (its back at y = 0) or lying."""
    if lod > 0:
        return []

    def build():
        wood = ("timber-light", "plain")
        for x in (-0.18, 0.18):
            pts = [(x, 0.5, 0.0), (x, -0.42, 0.0), (x, -0.5, 0.04), (x, -0.53, 0.12), (x, -0.48, 0.18)]
            dk.tube(bm, pts, 0.012, ("steel", "metal"), sides=4)
            for y in (-0.3, 0.0, 0.3):
                dk.beam(bm, (x, y, 0.0), (x, y, 0.24), 0.04, 0.04, wood)
            dk.beam(bm, (x, -0.42, 0.24), (x, 0.48, 0.24), 0.04, 0.035, wood, c=0.006)
        for y in range(7):
            yy = -0.36 + y * 0.13
            dk.cbox(bm, (-0.21, yy, 0.26), (0.21, yy + 0.1, 0.29), wood, c=0.006)
        dk.cbox(bm, (-0.21, -0.48, 0.18), (0.21, -0.44, 0.24), wood, c=0.006)

    faces = _placed(bm, (0, 0, 0), 0.0, build)
    verts = list({v for f in faces for v in f.verts})
    if lean:  # stand it on its tail end, leaning back against the wall
        bmesh.ops.rotate(bm, verts=verts, cent=(0, 0.5, 0), matrix=Matrix.Rotation(math.radians(-72), 3, "X"))
        lo = min(v.co.z for v in verts)
        back = max(v.co.y for v in verts)
        bmesh.ops.translate(bm, verts=verts, vec=(0, -back, -lo))
    bmesh.ops.rotate(bm, verts=verts, cent=(0, 0, 0), matrix=Matrix.Rotation(rot, 3, "Z"))
    bmesh.ops.translate(bm, verts=verts, vec=Vector(loc))
    for f in faces:
        f.normal_update()
    return faces


def firewood(bm, loc=(0, 0, 0), rot=0.0, length=1.6, depth=0.5, lod=0):
    """A firewood stack showing its log ends, between two posts under a board roof, 1.15 m high overall. Returns
    (faces, (p0, p1)): the roof top line for a 60 x 14 cm snow roll."""
    if lod > 0:
        return []

    def build():
        stack_h = 0.98
        dk.gbox(bm, (-length / 2 + 0.06, -depth, 0.0), (length / 2 - 0.06, -0.02, stack_h), ("bark", "plain"),
                step=0.5, over={"-y": ("timber-light", "logends")}, skip=("-z",))
        for x in (-length / 2, length / 2 - 0.06):
            dk.cbox(bm, (x, -depth, 0), (x + 0.06, -depth + 0.06, 1.05), DARK, c=0.01)
            dk.cbox(bm, (x, -0.08, 0), (x + 0.06, -0.02, 1.12), DARK, c=0.01)
        # a board roof sloping to the front, 1.15 m at the wall
        dk.beam(bm, (-length / 2 - 0.08, -depth - 0.12, 1.06), (length / 2 + 0.08, -depth - 0.12, 1.06), 0.04, 0.02,
                DARK)
        back, front = Vector((0, -0.02, 1.13)), Vector((0, -depth - 0.12, 1.06))
        mid = (back + front) / 2
        dk.beam(bm, mid - Vector((length / 2 + 0.08, 0, 0)), mid + Vector((length / 2 + 0.08, 0, 0)),
                (back - front).length, 0.03, ("timber", "planks_v"), up=(0, -(back - front).z, (back - front).y))
        return Vector((-length / 2, -depth / 2 - 0.06, 1.15)), Vector((length / 2, -depth / 2 - 0.06, 1.15))

    faces, (p0, p1) = _placed(bm, loc, rot, build)
    m = Matrix.Translation(Vector(loc)) @ Matrix.Rotation(rot, 4, "Z")
    return faces, (m @ p0, m @ p1)


def wheelie_bins(bm, loc=(0, 0, 0), rot=0.0, count=2, colours=("motor-green", "graphite"), lod=0):
    """`count` wheelie bins side by side, each 0.6 m wide, 0.7 m deep and 1.0 m high with its lid, backs at y = 0."""
    if lod > 0:
        return []

    def build():
        for i in range(count):
            x = (i - (count - 1) / 2) * 0.66
            body = (colours[i % len(colours)], "plain")
            dk.cbox(bm, (x - 0.28, -0.66, 0.06), (x + 0.28, -0.04, 0.95), body, c=0.02)
            dk.cbox(bm, (x - 0.30, -0.70, 0.95), (x + 0.30, 0.0, 1.0), body, c=0.012)
            dk.tube(bm, [(x - 0.27, -0.02, 0.95), (x + 0.27, -0.02, 0.95)], 0.015, ("rubber", "plain"), sides=6)
            for sx in (-0.24, 0.24):
                dk.tube(bm, [(x + sx - 0.03, -0.08, 0.08), (x + sx + 0.03, -0.08, 0.08)], 0.08, ("rubber", "plain"), 8)

    return _placed(bm, loc, rot, build)


def house_number(bm, loc=(0, 0, 0), rot=0.0, lod=0):
    """An enamel house number plate, 20 x 15 cm, 2 cm off the wall."""
    if lod > 0:
        return []

    def build():
        dk.cbox(bm, (-0.10, -0.02, -0.075), (0.10, 0.0, 0.075), ("navy", "metal"), c=0.004)
        dk.gbox(bm, (-0.035, -0.024, -0.045), (0.035, -0.02, 0.045), ("snow", "plain"), step=None)

    return _placed(bm, loc, rot, build)


def door_mat(bm, loc=(0, 0, 0), rot=0.0, lod=0):
    """A coir door mat, 0.8 x 0.5 m, 1.5 cm thick."""
    if lod > 0:
        return []

    def build():
        dk.cbox(bm, (-0.4, -0.25, 0.0), (0.4, 0.25, 0.015), ("hay", "fabric"), c=0.005)

    return _placed(bm, loc, rot, build)


def flower_box(bm, loc=(0, 0, 0), rot=0.0, length=1.2, sprigs=6, seed=0, lod=0):
    """A flower box 22 cm high and 22 cm deep on two brackets, its back against the wall at y = 0 and its bottom
    at z = 0, with `sprigs` fir sprigs (squashed octahedra, 16-22 cm). Returns (faces, (p0, p1)): the top line for
    a 24 x 8 cm snow roll."""
    if lod > 0:
        return []
    rng = random.Random(seed)

    def build():
        dk.cbox(bm, (-length / 2, -0.22, 0.0), (length / 2, 0.0, 0.22), ("timber", "planks_h"), c=0.008)
        dk.gbox(bm, (-length / 2 + 0.02, -0.20, 0.19), (length / 2 - 0.02, -0.02, 0.2), ("earth", "plain"), step=None)
        for x in (-length / 2 + 0.15, length / 2 - 0.15):
            dk.beam(bm, (x, 0.0, -0.22), (x, -0.18, 0.0), 0.04, 0.04, DARK)
            dk.beam(bm, (x, 0.0, -0.22), (x, 0.0, 0.0), 0.04, 0.03, DARK)
        for i in range(sprigs):
            x = -length / 2 + (i + 0.5) * length / sprigs + rng.uniform(-0.04, 0.04)
            h = rng.uniform(0.16, 0.22)
            c = Vector((x, -0.11 + rng.uniform(-0.03, 0.03), 0.20 + h / 2))
            w = h * 0.45
            pts = [c + Vector(p) for p in ((w, 0, 0), (0, w * 0.6, 0), (-w, 0, 0), (0, -w * 0.6, 0))]
            ring = [bm.verts.new(p) for p in pts]
            top, bottom = bm.verts.new(c + Vector((0, 0, h / 2))), bm.verts.new(c - Vector((0, 0, h / 2)))
            for k in range(4):
                a, b = ring[k], ring[(k + 1) % 4]
                mid = (a.co + b.co) / 2
                dk._face(bm, [a, b, top], ("pine", "plain"), mid - c + Vector((0, 0, 0.01)))
                dk._face(bm, [b, a, bottom], ("pine", "plain"), mid - c - Vector((0, 0, 0.01)))
        return Vector((-length / 2, -0.11, 0.22)), Vector((length / 2, -0.11, 0.22))

    faces, (p0, p1) = _placed(bm, loc, rot, build)
    m = Matrix.Translation(Vector(loc)) @ Matrix.Rotation(rot, 4, "Z")
    return faces, (m @ p0, m @ p1)
