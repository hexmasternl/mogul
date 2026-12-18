"""The shared detail kit (look-and-feel §8.2, game-art-detail-foundation design D6).

Every helper adds faces to a bmesh and tags each face with a palette swatch and a detail kind (§8.3), stored in
three int face layers that survive `bm.to_mesh` as face attributes:

    mogul_swatch  1 + index in mb.SWATCHES (0 = untagged)
    mogul_kind    mb.kind_code(kind): 1 + index in mb.KIND_NAMES (0 = untagged, 255 = unknown kind)
    mogul_roof    1 on faces of a snow-collecting roof (Unity remaps them to the detail roof variant)

Lit parts also carry a night tag (game-art-detail-night-look design D1) in two more face layers, `mogul_night`
(mb.NIGHT_WINDOW 1, NIGHT_ENTRANCE 2, NIGHT_POOL 3, NIGHT_NEON 4) and `mogul_night_seed` (the part's seed in
(0, 1]); `mb.export_fbx` turns them into the `NightLight` and `NightPane` UV sets. `window` and `door` tag their
glass as windows, `lantern` its glass as an entrance light, `light_pool` a disc under it; `night(bm, faces, kind,
seed)` tags any other part (name boards, string lights, neon).

A tag is a tuple (swatch, kind) or (swatch, kind, roof). `mogul_blender.finish` turns the tags into UVs, the `AO`
colour and the per-kind materials.

Frame: 1 unit = 1 m, Z up, the front at -Y. Walls are addressed by their outward side: "front" (-Y), "back" (+Y),
"left" (-X), "right" (+X); `pos` is the wall plane coordinate (y or x), `a` the coordinate along the wall (x or y)
and `d` the distance out of the wall plane (negative = into the opening).

Run inside Blender 5.2 with art/blender on sys.path:  import detail_kit as dk
Measures are the approved pilot's (look-and-feel §8.5, §8.6) as defaults. `lod` > 0 drops grids and bevels.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

SWATCH_LAYER = "mogul_swatch"
KIND_LAYER = "mogul_kind"
ROOF_LAYER = "mogul_roof"

GRID_STEP = 1.0       # wall and deck grid for the vertex AO (§8.9)
REVEAL = 0.18         # depth of an opening's reveal
MIN_BEVEL = 0.004     # cbox falls back to a plain box below this bevel
CAP_T = 0.42          # Heavy roof cap thickness
SNOW = ("snow", "snow")
ICE = ("snow-shade", "ice")

OUT = {"front": Vector((0, -1, 0)), "back": Vector((0, 1, 0)), "left": Vector((-1, 0, 0)), "right": Vector((1, 0, 0))}
SIDES = ("+x", "-x", "+y", "-y", "+z", "-z")


# --- tags -------------------------------------------------------------------------------------------------------


def layers(bm):
    ints = bm.faces.layers.int
    return tuple(ints.get(n) or ints.new(n) for n in (SWATCH_LAYER, KIND_LAYER, ROOF_LAYER))


NIGHT_KIND_LAYER = "mogul_night"
NIGHT_SEED_LAYER = "mogul_night_seed"


def night_layers(bm):
    ints, floats = bm.faces.layers.int, bm.faces.layers.float
    return ints.get(NIGHT_KIND_LAYER) or ints.new(NIGHT_KIND_LAYER), \
        floats.get(NIGHT_SEED_LAYER) or floats.new(NIGHT_SEED_LAYER)


def night(bm, faces, kind, seed):
    """Tags `faces` as a night part of `kind` (mb.NIGHT_*) with `seed` in (0, 1]; returns the seed."""
    lk, ls = night_layers(bm)
    for f in faces:
        f[lk] = kind
        f[ls] = seed
    return seed


def _since(bm, n0):
    """The faces added to `bm` since it had `n0` faces."""
    bm.faces.ensure_lookup_table()
    return [bm.faces[i] for i in range(n0, len(bm.faces))]


def norm_tag(tag):
    """(swatch, kind, roof) from a 2- or 3-tuple; raises on an unknown swatch."""
    swatch, kind = tag[0], tag[1]
    roof = bool(tag[2]) if len(tag) > 2 else False
    if swatch not in mb.SWATCHES:
        raise ValueError(f"unknown palette swatch {swatch!r}")
    return swatch, kind, roof


def set_tag(bm, face, tag):
    swatch, kind, roof = norm_tag(tag)
    ls, lk, lr = layers(bm)
    face[ls] = mb.SWATCHES.index(swatch) + 1
    face[lk] = mb.kind_code(kind)
    face[lr] = 1 if roof else 0


def get_tag(bm, face):
    """(swatch, kind, roof) of a tagged face, None if untagged."""
    ls, lk, lr = layers(bm)
    if face[ls] == 0 or face[lk] == 0:
        return None
    kind = mb.KIND_NAMES[face[lk] - 1] if face[lk] <= len(mb.KIND_NAMES) else "?"
    return mb.SWATCHES[face[ls] - 1], kind, bool(face[lr])


def _face(bm, verts, tag, out=None):
    """A face from existing verts, flipped to face `out` when given."""
    f = bm.faces.new(verts)
    f.normal_update()
    if out is not None and f.normal.dot(out) < 0:
        f.normal_flip()
    set_tag(bm, f, tag)
    return f


def _poly(bm, points, tag, out=None):
    return _face(bm, [bm.verts.new(p) for p in points], tag, out)


def _grid(bm, o, du, dv, nu, nv, tag, out):
    """A rectangle o + du * [0, 1] + dv * [0, 1] as nu x nv welded quads."""
    o, du, dv = Vector(o), Vector(du), Vector(dv)
    vs = [[bm.verts.new(o + du * (i / nu) + dv * (j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]
    return [_face(bm, [vs[i][j], vs[i + 1][j], vs[i + 1][j + 1], vs[i][j + 1]], tag, out)
            for i in range(nu) for j in range(nv)]


def _cells(length, step):
    return max(1, round(length / step)) if step else 1


# --- boxes ------------------------------------------------------------------------------------------------------


def _obox(bm, centre, axes, half, tag, c=0.0, step=None, over=None, skip=()):
    """An oriented box: centre, three unit axes and half extents. Chamfered by `c` (6 faces, 12 edge strips,
    8 corner triangles) or gridded at about `step` m. `over` maps a side ("+x".."-z", in the box's own axes) to a
    tag, `skip` lists sides to leave out."""
    centre = Vector(centre)
    e = [Vector(a).normalized() for a in axes]
    h = list(half)
    over = over or {}
    c = min(c, 0.45 * min(h)) if c else 0.0
    bevel = c >= MIN_BEVEL
    faces = []

    def side_tag(a, s):
        return over.get(("+" if s > 0 else "-") + "xyz"[a], tag)

    def point(signs, axis):
        p = centre.copy()
        for i in range(3):
            inset = 0.0 if (not bevel or i == axis) else c
            p += e[i] * (signs[i] * (h[i] - inset))
        return p

    for a in range(3):
        b, d = (a + 1) % 3, (a + 2) % 3
        for s in (1, -1):
            if (("+" if s > 0 else "-") + "xyz"[a]) in skip:
                continue
            signs = [0, 0, 0]
            signs[a], signs[b], signs[d] = s, -1, -1
            o = point(signs, a)
            signs[b] = 1
            ub = point(signs, a) - o
            signs[b], signs[d] = -1, 1
            vd = point(signs, a) - o
            faces += _grid(bm, o, ub, vd, _cells(ub.length, step), _cells(vd.length, step), side_tag(a, s), e[a] * s)
    if not bevel:
        return faces
    for a in range(3):
        for b in range(a + 1, 3):
            t = 3 - a - b
            for sa in (1, -1):
                for sb in (1, -1):
                    pts = []
                    for st, ax in ((-1, a), (1, a), (1, b), (-1, b)):
                        signs = [0, 0, 0]
                        signs[a], signs[b], signs[t] = sa, sb, st
                        pts.append(point(signs, ax))
                    faces.append(_poly(bm, pts, tag, e[a] * sa + e[b] * sb))
    for sx in (1, -1):
        for sy in (1, -1):
            for sz in (1, -1):
                signs = (sx, sy, sz)
                faces.append(_poly(bm, [point(signs, i) for i in range(3)], tag, e[0] * sx + e[1] * sy + e[2] * sz))
    return faces


def _lohi(lo, hi):
    lo2 = Vector([min(lo[i], hi[i]) for i in range(3)])
    hi2 = Vector([max(lo[i], hi[i]) for i in range(3)])
    return (lo2 + hi2) / 2, (hi2 - lo2) / 2


AXES = ((1, 0, 0), (0, 1, 0), (0, 0, 1))


def gbox(bm, lo, hi, tag, step=GRID_STEP, over=None, skip=()):
    """Axis box whose faces are a grid of about `step` m (None or 0: one quad per side)."""
    centre, half = _lohi(lo, hi)
    return _obox(bm, centre, AXES, half, tag, 0.0, step, over, skip)


def cbox(bm, lo, hi, tag, c=0.02, over=None, skip=(), lod=0):
    """Chamfered axis box; a plain box below 4 mm or on LOD1+."""
    centre, half = _lohi(lo, hi)
    return _obox(bm, centre, AXES, half, tag, 0.0 if lod else c, None, over, skip)


def beam(bm, p0, p1, w, h, tag, up=(0, 0, 1), c=0.0, lod=0):
    """A rectangular beam from p0 to p1, `w` wide and `h` high (along `up`), optionally chamfered."""
    p0, p1 = Vector(p0), Vector(p1)
    ex = (p1 - p0).normalized()
    up = Vector(up)
    if abs(up.normalized().dot(ex)) > 0.999:
        up = Vector((0, 1, 0)) if abs(ex.y) < 0.9 else Vector((1, 0, 0))
    ey = up.cross(ex).normalized()
    ez = ex.cross(ey).normalized()
    return _obox(bm, (p0 + p1) / 2, (ex, ey, ez), ((p1 - p0).length / 2, w / 2, h / 2), tag, 0.0 if lod else c)


# --- tubes and lofts --------------------------------------------------------------------------------------------


def tube(bm, points, r, tag, sides=6, caps=True):
    """A round tube along a polyline (mitred at the joints), capped at both ends."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    tangents = []
    for i in range(n):
        a = (pts[i] - pts[i - 1]).normalized() if i > 0 else None
        b = (pts[i + 1] - pts[i]).normalized() if i < n - 1 else None
        tangents.append(((a or b) + (b or a)).normalized())
    ref = Vector((0, 0, 1)) if abs(tangents[0].z) < 0.9 else Vector((1, 0, 0))
    normal = (ref - tangents[0] * ref.dot(tangents[0])).normalized()
    rings = []
    for i in range(n):
        t = tangents[i]
        normal = (normal - t * normal.dot(t)).normalized()
        binormal = t.cross(normal)
        miter, bend = 1.0, None
        if 0 < i < n - 1:
            d0, d1 = (pts[i] - pts[i - 1]).normalized(), (pts[i + 1] - pts[i]).normalized()
            miter = 1.0 / max(0.3, d0.dot(t))
            k = d1 - d0
            k -= t * k.dot(t)
            bend = k.normalized() if k.length > 1e-6 else None
        ring = []
        for k in range(sides):
            ang = 2 * math.pi * k / sides
            offset = normal * math.cos(ang) + binormal * math.sin(ang)
            if bend is not None:  # stretch across the bend so the tube keeps its radius on both segments
                offset += bend * (offset.dot(bend) * (miter - 1.0))
            ring.append(pts[i] + offset * r)
        rings.append(ring)
    vrings = [[bm.verts.new(p) for p in ring] for ring in rings]
    faces = []
    for i in range(n - 1):
        r0, r1 = vrings[i], vrings[i + 1]
        mid = (pts[i] + pts[i + 1]) / 2
        for k in range(sides):
            j = (k + 1) % sides
            q = [r0[k], r0[j], r1[j], r1[k]]
            centre = sum((v.co for v in q), Vector()) / 4
            faces.append(_face(bm, q, tag, centre - mid))
    if caps:
        faces.append(_face(bm, vrings[0], tag, -tangents[0]))
        faces.append(_face(bm, vrings[-1], tag, tangents[-1]))
    return faces


def loft(bm, rings, tag, caps=True):
    """Closed rings of equal length joined in order; the ends capped. Normals face away from the ring centres."""
    vrings = [[bm.verts.new(Vector(p)) for p in ring] for ring in rings]
    centres = [sum((Vector(p) for p in ring), Vector()) / len(ring) for ring in rings]
    n = len(vrings[0])
    faces = []
    for i in range(len(vrings) - 1):
        r0, r1 = vrings[i], vrings[i + 1]
        axis = (centres[i] + centres[i + 1]) / 2
        for k in range(n):
            j = (k + 1) % n
            q = [r0[k], r0[j], r1[j], r1[k]]
            centre = sum((v.co for v in q), Vector()) / 4
            faces.append(_face(bm, q, tag, centre - axis))
    if caps:
        faces.append(_face(bm, vrings[0], tag, centres[0] - centres[1]))
        faces.append(_face(bm, vrings[-1], tag, centres[-1] - centres[-2]))
    return faces


# --- walls ------------------------------------------------------------------------------------------------------


def wall_point(side, pos, a, z, d=0.0):
    """A point on a wall: `a` along it, `z` up, `d` out of the wall plane."""
    base = Vector((a, pos, z)) if side in ("front", "back") else Vector((pos, a, z))
    return base + OUT[side] * d


def along_vec(side):
    return Vector((1, 0, 0)) if side in ("front", "back") else Vector((0, 1, 0))


def wbox(bm, side, pos, a0, a1, z0, z1, d0, d1, tag, c=0.0, over=None, lod=0):
    """An axis box in wall coordinates (a0..a1 along, z0..z1 up, d0..d1 out)."""
    return cbox(bm, wall_point(side, pos, a0, z0, d0), wall_point(side, pos, a1, z1, d1), tag, c, over, lod=lod)


def _breaks(lo, hi, cuts, step):
    pts = sorted({lo, hi, *[x for x in cuts if lo < x < hi]})
    out = [pts[0]]
    for x0, x1 in zip(pts, pts[1:]):
        n = _cells(x1 - x0, step)
        out += [x0 + (x1 - x0) * k / n for k in range(1, n + 1)]
    return out


def wall(bm, side, pos, a0, a1, z0, z1, openings, tag, limit=None, step=GRID_STEP, reveal=REVEAL,
         reveal_tag=None, lod=0):
    """A one-sided wall with real openings and their reveals. Openings are (centre, width, bottom, top) along the
    wall; the reveals run `reveal` m into the wall. `limit(a)` clips the top (gables). The wall is a welded grid of
    about `step` m (one cell per span on LOD1+)."""
    step = step if lod == 0 else None
    out = OUT[side]
    cuts_a = [(a0 + a1) / 2]
    cuts_z = []
    for c, w, b, t in openings:
        cuts_a += [c - w / 2, c + w / 2]
        cuts_z += [b, t]
    if limit is not None:
        top = max(z1, *(limit(a) for a in (a0, a1, (a0 + a1) / 2)))
        z1 = top
    as_ = _breaks(a0, a1, cuts_a, step)
    zs = _breaks(z0, z1, cuts_z, step)
    verts = {}

    def vert(a, z):
        if limit is not None:
            z = min(z, limit(a))
        key = (round(a, 5), round(z, 5))
        if key not in verts:
            verts[key] = bm.verts.new(wall_point(side, pos, a, z))
        return verts[key]

    faces = []
    for ia in range(len(as_) - 1):
        for iz in range(len(zs) - 1):
            ca, cb, za, zb = as_[ia], as_[ia + 1], zs[iz], zs[iz + 1]
            am, zm = (ca + cb) / 2, (za + zb) / 2
            if any(c - w / 2 < am < c + w / 2 and b < zm < t for c, w, b, t in openings):
                continue
            if limit is not None and za >= min(limit(ca), limit(cb)) - 1e-6 and za >= max(limit(ca), limit(cb)) - 1e-6:
                continue
            quad = [vert(ca, za), vert(cb, za), vert(cb, zb), vert(ca, zb)]
            uniq = []
            for v in quad:
                if v not in uniq:
                    uniq.append(v)
            if len(uniq) < 3:
                continue
            faces.append(_face(bm, uniq, tag, out))
    rtag = reveal_tag or tag
    al = along_vec(side)
    for c, w, b, t in openings:
        l, r = c - w / 2, c + w / 2
        p = lambda a, z, d: wall_point(side, pos, a, z, d)
        faces.append(_poly(bm, [p(l, b, 0), p(l, t, 0), p(l, t, -reveal), p(l, b, -reveal)], rtag, al))
        faces.append(_poly(bm, [p(r, b, 0), p(r, t, 0), p(r, t, -reveal), p(r, b, -reveal)], rtag, -al))
        faces.append(_poly(bm, [p(l, b, 0), p(r, b, 0), p(r, b, -reveal), p(l, b, -reveal)], rtag, Vector((0, 0, 1))))
        faces.append(_poly(bm, [p(l, t, 0), p(r, t, 0), p(r, t, -reveal), p(l, t, -reveal)], rtag, Vector((0, 0, -1))))
    return faces


# --- windows, doors, lanterns (§8.6) ----------------------------------------------------------------------------


def window(bm, side, pos, a, sill_z, w=1.1, h=1.3, frame=("snow", "plain"), trim=("timber-dark", "plain"),
           shutter=("motor-green", "louvre"), shutters=True, glass=("glass", "glass"), glass_depth=0.11, lod=0):
    """The parts of a window in an opening (centre `a`, width `w`, from `sill_z` to `sill_z + h`) that `wall` cut:
    glass 11 cm behind the face, a 7 cm white frame with a mullion and a transom at 68 %, side trim 10 cm, a 13 cm
    head board with a 6 cm drip, a sill 12 cm wider each side (7 cm thick, 9 cm proud) and louvred shutters.
    LOD1+: glass and sill only. Returns the sill's top centre line (p0, p1) for a snow roll."""
    l, r, b, t = a - w / 2, a + w / 2, sill_z, sill_z + h
    al, out = along_vec(side), OUT[side]
    p = lambda aa, z, d: wall_point(side, pos, aa, z, d)
    pane = _poly(bm, [p(l, b, -glass_depth), p(r, b, -glass_depth), p(r, t, -glass_depth), p(l, t, -glass_depth)],
                 glass, out)
    night(bm, [pane], mb.NIGHT_WINDOW, mb.part_seed(p(a, (b + t) / 2, 0.0)))
    sill_d0, sill_d1 = -glass_depth, 0.09
    wbox(bm, side, pos, l - 0.12, r + 0.12, b - 0.07, b, sill_d0, sill_d1, trim, c=0.012, lod=lod)
    if lod == 0:
        fw, fd0, fd1 = 0.07, -0.12, -0.04
        wbox(bm, side, pos, l, l + fw, b, t, fd0, fd1, frame)
        wbox(bm, side, pos, r - fw, r, b, t, fd0, fd1, frame)
        wbox(bm, side, pos, l + fw, r - fw, b, b + fw, fd0, fd1, frame)
        wbox(bm, side, pos, l + fw, r - fw, t - fw, t, fd0, fd1, frame)
        zt = b + 0.68 * h
        wbox(bm, side, pos, l + fw, r - fw, zt - 0.025, zt + 0.025, -0.10, -0.06, frame)
        wbox(bm, side, pos, a - 0.025, a + 0.025, b + fw, zt - 0.025, -0.10, -0.06, frame)
        wbox(bm, side, pos, l - 0.10, l, b, t, 0.0, 0.03, trim)
        wbox(bm, side, pos, r, r + 0.10, b, t, 0.0, 0.03, trim)
        wbox(bm, side, pos, l - 0.10, r + 0.10, t, t + 0.13, 0.0, 0.04, trim)
        wbox(bm, side, pos, l - 0.12, r + 0.12, t + 0.13, t + 0.155, 0.0, 0.06, trim)
        if shutters:
            sw = w / 2
            wbox(bm, side, pos, l - 0.10 - sw, l - 0.10, b, t, 0.02, 0.055, shutter)
            wbox(bm, side, pos, r + 0.10, r + 0.10 + sw, b, t, 0.02, 0.055, shutter)
    dm = (sill_d0 + sill_d1) / 2
    return p(l - 0.12, b, dm), p(r + 0.12, b, dm)


def door(bm, side, pos, a, z0, w=1.0, h=2.1, leaf=("timber-dark", "planks_v"), frame=("timber-dark", "plain"),
         handle=("brass", "metal"), glass=("glass", "glass"), lod=0):
    """A door in an opening `wall` cut: 8 cm frame, a planks_v leaf 10 cm behind the face with two raised panels
    and a glazed light above them, a brass handle and a 14 cm head trim. LOD1+: the leaf only."""
    l, r, t = a - w / 2, a + w / 2, z0 + h
    out = OUT[side]
    p = lambda aa, z, d: wall_point(side, pos, aa, z, d)
    fw, ld = 0.08, -0.10
    if lod > 0:
        _poly(bm, [p(l, z0, ld), p(r, z0, ld), p(r, t, ld), p(l, t, ld)], leaf, out)
        return
    wbox(bm, side, pos, l, l + fw, z0, t, -0.14, 0.0, frame)
    wbox(bm, side, pos, r - fw, r, z0, t, -0.14, 0.0, frame)
    wbox(bm, side, pos, l + fw, r - fw, t - fw, t, -0.14, 0.0, frame)
    li, ri, lt = l + fw, r - fw, t - fw
    glass_b = z0 + 1.55
    _poly(bm, [p(li, z0, ld), p(ri, z0, ld), p(ri, glass_b, ld), p(li, glass_b, ld)], leaf, out)
    wbox(bm, side, pos, li, ri, glass_b, glass_b + 0.06, ld, ld + 0.02, leaf)
    pane = _poly(bm, [p(li, glass_b + 0.06, ld - 0.01), p(ri, glass_b + 0.06, ld - 0.01), p(ri, lt, ld - 0.01),
                      p(li, lt, ld - 0.01)], glass, out)
    night(bm, [pane], mb.NIGHT_WINDOW, mb.part_seed(p(a, lt, 0.0)))
    for pb, pt in ((z0 + 0.15, z0 + 0.75), (z0 + 0.85, z0 + 1.45)):
        wbox(bm, side, pos, li + 0.1, ri - 0.1, pb, pt, ld, ld + 0.02, leaf, c=0.008)
    wbox(bm, side, pos, ri - 0.16, ri - 0.04, z0 + 1.0, z0 + 1.03, ld, ld + 0.06, handle)
    wbox(bm, side, pos, l - fw, r + fw, t, t + 0.14, 0.0, 0.04, frame)


def lantern(bm, side, pos, a, z=2.15, body=("graphite", "metal"), lit=("lit-warm", "lit"), lod=0):
    """A wall lantern: graphite body and lit glass 16 x 24 cm, 25 cm off the wall, the glass centred at `z`. The
    glass is a night entrance light (kind 2) at every LOD; returns its seed (for `light_pool`)."""
    d = 0.25
    p = lambda aa, zz, dd: wall_point(side, pos, aa, zz, dd)
    gb, gt = z - 0.12, z + 0.12
    beam(bm, p(a, gt + 0.06, 0.0), p(a, gt + 0.06, d), 0.03, 0.03, body)
    n0 = len(bm.faces)
    wbox(bm, side, pos, a - 0.08, a + 0.08, gb, gt, d - 0.08, d + 0.08, lit)
    seed = night(bm, _since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(p(a, z, d)))
    wbox(bm, side, pos, a - 0.11, a + 0.11, gt, gt + 0.06, d - 0.11, d + 0.11, body, c=0.008, lod=lod)
    wbox(bm, side, pos, a - 0.10, a + 0.10, gb - 0.04, gb, d - 0.10, d + 0.10, body)
    return seed


def light_pool(bm, centre, radius, seed, segments=14, lift=0.02, tag=("snow", "plain"), lod=0):
    """The light pool under a lamp (game-art-detail-night-look D5): a flat disc of `segments` (12-16) triangles
    `lift` above the ground snow at `centre`, `radius` 1.25 m under a lantern, 2 m under a canopy, on the snow swatch
    (invisible by day) and carrying the lamp's `seed`, so it fades with it. LOD0 only (the shader fades it out before
    the LOD1 switch); returns the faces, [] on LOD1+. Kind `plain`, so `split_snow` leaves it on the body."""
    if lod > 0:
        return []
    c = Vector(centre) + Vector((0, 0, lift))
    mid = bm.verts.new(c)
    rim = [bm.verts.new(c + Vector((math.cos(2 * math.pi * i / segments), math.sin(2 * math.pi * i / segments), 0))
                        * radius) for i in range(segments)]
    faces = [_face(bm, [mid, rim[i], rim[(i + 1) % segments]], tag, Vector((0, 0, 1))) for i in range(segments)]
    night(bm, faces, mb.NIGHT_POOL, seed)
    return faces


# --- snow (§8.5) ------------------------------------------------------------------------------------------------


def _horizontal_frame(p0, p1):
    p0, p1 = Vector(p0), Vector(p1)
    ex = p1 - p0
    length = ex.length
    ex.normalize()
    ey = Vector((0, 0, 1)).cross(ex).normalized()
    return p0, ex, ey, length


def snow_roll(bm, p0, p1, width=0.16, height=0.15, lod=0, tag=SNOW):
    """Rounded snow along a horizontal ledge from p0 to p1 (bottom centre line): a 7-point profile (3 on LOD1+),
    the ends shrunk to 75 %. Rail tops 16 x 15 cm, sills 16 x 9, flower boxes 24 x 8, chimney cap 50 x 12,
    firewood roof 60 x 14."""
    o, ex, ey, length = _horizontal_frame(p0, p1)
    w = width / 2
    if lod == 0:
        prof = [(-w, 0), (w, 0), (w * 1.1, height * 0.45), (w * 0.6, height * 0.9), (0, height),
                (-w * 0.6, height * 0.9), (-w * 1.1, height * 0.45)]
    else:
        prof = [(-w, 0), (w, 0), (0, height)]
    end = min(0.15, length / 3)
    stations = [(0.0, 0.75), (end, 1.0), (length - end, 1.0), (length, 0.75)]
    rings = [[o + ex * s + ey * (y * k) + Vector((0, 0, z * k)) for y, z in prof] for s, k in stations]
    return loft(bm, rings, tag)


def roof_cap(bm, cx, cy, length, span, eave_z, along="x", pitch=25.0, over_side=1.0, over_gable=1.0, thick=0.22,
             cap=CAP_T, stations=16, seed=0, lod=0, tag=SNOW):
    """The Heavy snow cap over a gable roof (ridge along `along`, centred on cx, cy): `cap` m thick over the roof
    top, rounding over the ridge 4 cm higher, ending at each eave in a drooping 6-point lip that reaches 31 cm past
    the eave and 13 cm below it. Inner stations get jitter (-3..+5 cm out, -5..+3 cm down per lip point); the end
    stations shrink to 90 % and drop 10 cm. One segment on LOD1+."""
    rng = random.Random(seed)
    tn = math.tan(math.radians(pitch))
    cos = math.cos(math.radians(pitch))
    half = span / 2 + over_side
    top = eave_z + (span / 2) * tn + thick          # roof top surface at the ridge
    low = top - half * tn                           # roof top surface at the eave edge
    if lod == 0:
        nose = [(0.02, -0.03), (0.16, -0.13), (0.27, -0.10), (0.31, 0.05), (0.24, cap * 0.75), (0.08, cap / cos * 0.95)]
    else:
        nose = [(0.14, -0.08), (0.31, 0.1), (0.05, cap / cos)]
    ridge_top = top + cap / cos + 0.04

    def profile(jitter):
        def side(sgn):
            pts = [(sgn * half, low)]
            for ds, dz in nose:
                if jitter:
                    ds += rng.uniform(-0.03, 0.05)
                    dz += rng.uniform(-0.05, 0.03)
                pts.append((sgn * (half + ds), low + dz))
            return pts
        right, left = side(1), side(-1)
        return [(0.0, top), *right, (0.0, ridge_top), *reversed(left)]

    def shrink(prof, k, drop):
        return [(s * k, top + (z - top) * k - drop) for s, z in prof]

    a0, a1 = -length / 2 - over_gable, length / 2 + over_gable
    n = max(2, stations if lod == 0 else 2)
    st = []
    for i in range(n):
        a = a0 + (a1 - a0) * i / (n - 1)
        prof = profile(lod == 0 and 0 < i < n - 1)
        if lod == 0 and i in (0, n - 1):
            prof = shrink(prof, 0.9, 0.10)
        st.append((a, prof))

    def to3(a, s, z):
        return Vector((cx + a, cy + s, z)) if along == "x" else Vector((cx + s, cy + a, z))

    return loft(bm, [[to3(a, s, z) for s, z in prof] for a, prof in st], tag)


def icicles(bm, p0, p1, seed=0, lod=0, tag=ICE):
    """Icicles hanging from the eave line p0 -> p1: a 5-sided cone every 20-40 cm with 60 % chance, radius
    2.5-5.5 cm, length 8-50 cm (one in five 1.6 x longer). None on LOD1+."""
    if lod > 0:
        return []
    rng = random.Random(seed)
    o, ex, ey, length = _horizontal_frame(p0, p1)
    faces = []
    s = rng.uniform(0.1, 0.3)
    while s < length - 0.05:
        if rng.random() < 0.6:
            r = rng.uniform(0.025, 0.055)
            ln = rng.uniform(0.08, 0.5) * (1.6 if rng.random() < 0.2 else 1.0)
            c = o + ex * s
            ring = [bm.verts.new(c + ex * (r * math.cos(2 * math.pi * k / 5)) + ey * (r * math.sin(2 * math.pi * k / 5)))
                    for k in range(5)]
            tip = bm.verts.new(c - Vector((0, 0, ln)))
            for k in range(5):
                q = [ring[k], ring[(k + 1) % 5], tip]
                mid = (ring[k].co + ring[(k + 1) % 5].co) / 2
                faces.append(_face(bm, q, tag, mid - c))
            faces.append(_face(bm, ring, tag, Vector((0, 0, 1))))
        s += rng.uniform(0.2, 0.4)
    return faces


def bank(bm, p0, p1, width=2.4, height=0.45, gaps=(), seed=0, lod=0, tag=SNOW):
    """A lumpy snow bank along p0 -> p1 (its centre line on the ground, usually 45 cm beyond the drip line):
    2.4 m wide, 45 cm high at 75-115 % per station every 0.8 m, with wide shallow skirts that grow out of the
    ground snow. `gaps` are (from, to) distances along the line left open (doors, steps)."""
    rng = random.Random(seed)
    o, ex, ey, length = _horizontal_frame(p0, p1)
    k = width / 2.4
    if lod == 0:
        base = [(-2.0, -0.03), (-1.2, 0.07), (-0.75, 0.6), (-0.3, 0.95), (0.3, 1.0), (0.75, 0.62), (1.2, 0.08),
                (2.0, -0.03)]
        spacing = 0.8
    else:
        base = [(-1.8, -0.03), (-0.5, 0.85), (0.5, 0.85), (1.8, -0.03)]
        spacing = 2.4
    spans, start = [], 0.0
    for g0, g1 in sorted(gaps):
        if g0 > start:
            spans.append((start, min(g0, length)))
        start = max(start, g1)
    if start < length:
        spans.append((start, length))
    faces = []
    for s0, s1 in spans:
        if s1 - s0 < 0.3:
            continue
        n = max(1, round((s1 - s0) / spacing))
        rings = []
        for i in range(n + 1):
            s = s0 + (s1 - s0) * i / n
            end = i in (0, n)
            hk = 0.15 if end else rng.uniform(0.75, 1.15)
            wk = 0.55 if end else 1.0
            ring = []
            for y, z in base:
                jz = rng.uniform(-0.05, 0.05) if (lod == 0 and z > 0.1 and not end) else 0.0
                ring.append(o + ex * s + ey * (y * k * wk) + Vector((0, 0, z * height * hk + jz * height)))
            rings.append(ring)
        faces += loft(bm, rings, tag)
    return faces


# --- objects ----------------------------------------------------------------------------------------------------


def new_bmesh():
    bm = bmesh.new()
    layers(bm)
    night_layers(bm)
    return bm


def to_object(bm, name, parent=None, collection=None):
    """Writes the bmesh into a new mesh object (the tag layers become face attributes) and frees the bmesh."""
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    (collection or bpy.context.scene.collection).objects.link(obj)
    obj.parent = parent
    return obj


def untagged_faces(bm):
    ls, lk, _ = layers(bm)
    return [f for f in bm.faces if f[ls] == 0 or f[lk] == 0]


import detail_kit_props as props  # noqa: E402  (the props submodule uses the helpers above)
