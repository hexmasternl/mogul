"""The shared lift-line kit (game-art-detail-chair-lifts design D6; look-and-feel §7.2, §8.2).

Size-parameterised tower and carrier parts for every rope lift with masts and hanging carriers: the fixed-grip
chair lifts use it first, the detachables (#165) and gondolas (#166) call the same functions with their own radii,
gauges and seat counts. Nothing here is type-specific. It sits next to `lift_station_kit.py` (the station parts).

Every function adds tagged faces to a detail-kit bmesh (`dk.new_bmesh()`) and takes `lod` (> 0 drops bevels, small
parts and inner wheels). Frame: 1 unit = 1 m, Z up, +Y up the line, +X towards the up cable.

Towers (design D1, D2):
- `foundation`: a bevelled concrete block with a galvanised base flange and its bolts, the mast axis at the origin.
- `mast_segment`: a 1 m cone, bottom radius `r` and top radius `r * taper`, with a flat face towards -Y (the ladder
  side). The game stacks segment k with an X/Y scale of taper^k, so every joint matches and the mast narrows evenly.
- `ladder`: a ladder piece (two rails, rungs 0.33 m apart) standing off the mast face towards -Y. It is placed
  unscaled at the mast face of each segment, so the rungs keep their width and spacing on every tower.
- `work_platform`: a grated deck with a toe board and a railing, under a crossarm.
- `sheave_train`: side plates, a rocker and individual wheels: the two outer wheels 8-sided with a rubber tread, the
  inner ones 6-sided (LOD0); LOD1 one block.
Carriers: `grip` (clamp body on the cable), `hanger` (the arm down to the seat), `restraint_bar` (the bar with its
footrest, up or down).
"""
import math

from mathutils import Vector

import detail_kit as dk
import lift_station_kit as lsk

CONCRETE = lsk.CONCRETE
GALV = lsk.GALV
STEEL = lsk.STEEL
RUBBER = lsk.RUBBER
GRATE = ("galvanised", "louvre")        # grated walkway: the louvre kind's 5.5 cm slats read as grating
RUNG_EVERY = 1.0 / 3.0                  # 0.33 m: three rungs per 1 m ladder piece
LADDER_WIDTH = 0.4
LADDER_STANDOFF = 0.2


def _ring(centre, r, sides, phase, z):
    c = Vector(centre)
    return [c + Vector((r * math.cos(phase + 2 * math.pi * k / sides), r * math.sin(phase + 2 * math.pi * k / sides), z))
            for k in range(sides)]


def ladder_phase(sides):
    """The ring phase that puts a flat face square to -Y."""
    return -math.pi / 2 + math.pi / sides


# --- towers -----------------------------------------------------------------------------------------------------


def foundation(bm, half=0.8, top=0.5, depth=1.0, flange_r=0.42, bolts=0, lod=0):
    """Concrete foundation from `depth` below the ground to `top`, bevelled; a galvanised base flange on its top
    (LOD0) with `bolts` modelled bolt heads (default none: at play distance the flange's metal texture carries
    them, design D4)."""
    dk.cbox(bm, (-half, -half, -depth), (half, half, top), CONCRETE, c=0.05, lod=lod, skip=("-z",))
    if lod == 0:
        # an octagonal plate in line with the 8-sided mast: n-gon caps keep it at 28 triangles, so a 40 m gondola
        # tower on this shared foundation stays within its 1,600 (gondola-models)
        ph = ladder_phase(8)
        dk.loft(bm, [_ring((0, 0, 0), flange_r, 8, ph, top), _ring((0, 0, 0), flange_r, 8, ph, top + 0.05)], GALV)
        for i in range(bolts):
            a = 2 * math.pi * (i + 0.5) / bolts
            c = Vector(((flange_r - 0.07) * math.cos(a), (flange_r - 0.07) * math.sin(a), top + 0.05))
            dk.cbox(bm, c - Vector((0.025, 0.025, 0.0)), c + Vector((0.025, 0.025, 0.05)), STEEL, c=0.0)


def mast_segment(bm, r, taper, tag, sides=8, lod=0):
    """A 1 m open cone from radius `r` (z = 0) to `r * taper` (z = 1), a flat face towards -Y."""
    n = sides if lod == 0 else 4
    ph = ladder_phase(n)
    return dk.loft(bm, [_ring((0, 0, 0), r, n, ph, 0.0), _ring((0, 0, 0), r * taper, n, ph, 1.0)], tag, caps=False)


def ladder(bm, origin=(0, 0, 0), length=1.0, width=LADDER_WIDTH, standoff=LADDER_STANDOFF, tag=GALV, bracket=True,
           lod=0):
    """A ladder from `origin` (on the mast face) up `length` m, its rails `standoff` m out towards -Y: each rail a
    front and an outer face, rungs (one quad each, facing out and up) every 0.33 m, a bracket back to the mast.
    LOD1+: one dark strip."""
    o = Vector(origin)
    y = o.y - standoff
    w = width / 2
    if lod:
        return [dk._poly(bm, [(o.x - w, y, o.z), (o.x + w, y, o.z), (o.x + w, y, o.z + length), (o.x - w, y, o.z + length)],
                         tag, Vector((0, -1, 0)))]
    faces = []
    rw, rd = 0.05, 0.06
    for sx in (-1, 1):
        x = o.x + sx * w
        xi, xo = x - sx * rw / 2, x + sx * rw / 2
        faces.append(dk._poly(bm, [(xi, y, o.z), (xo, y, o.z), (xo, y, o.z + length), (xi, y, o.z + length)], tag,
                              Vector((0, -1, 0))))
        faces.append(dk._poly(bm, [(xo, y, o.z), (xo, y + rd, o.z), (xo, y + rd, o.z + length), (xo, y, o.z + length)],
                              tag, Vector((sx, 0, 0))))
    n = max(1, round(length / RUNG_EVERY))
    for i in range(n):
        z = o.z + RUNG_EVERY * (i + 0.5)
        faces.append(dk._poly(bm, [(o.x - w, y + 0.03, z - 0.02), (o.x + w, y + 0.03, z - 0.02), (o.x + w, y, z + 0.02),
                                   (o.x - w, y, z + 0.02)], tag, Vector((0, -1, 1))))
    if bracket:
        zb = o.z + length * 0.5 - 0.03
        faces.append(dk._poly(bm, [(o.x - 0.03, y, zb), (o.x - 0.03, o.y + 0.03, zb), (o.x - 0.03, o.y + 0.03, zb + 0.06),
                                   (o.x - 0.03, y, zb + 0.06)], tag, Vector((-1, 0, 0))))
        faces.append(dk._poly(bm, [(o.x - 0.03, y, zb + 0.06), (o.x - 0.03, o.y + 0.03, zb + 0.06),
                                   (o.x + 0.03, o.y + 0.03, zb + 0.06), (o.x + 0.03, y, zb + 0.06)], tag, Vector((0, 0, 1))))
    return faces


def sleeve(bm, z0, z1, r_collar, r_post, tag, sides=8, lod=0):
    """The head's post from z0 up to z1 with a collar at its foot wide enough to cover the mast top."""
    n = sides if lod == 0 else 4
    ph = ladder_phase(n)
    zc = z0 + 0.35
    rings = [_ring((0, 0, 0), r_collar, n, ph, z0), _ring((0, 0, 0), r_collar, n, ph, zc)]
    if lod == 0:
        rings.append(_ring((0, 0, 0), r_post, n, ph, zc + 0.12))
    rings.append(_ring((0, 0, 0), r_post, n, ph, z1))
    return dk.loft(bm, rings, tag, caps=False)


def work_platform(bm, x0, x1, y0, y1, z, rail=STEEL, rails=("-y", "-x", "+x"), lod=0):
    """A grated deck (top at z) with a toe board and a railing on the given sides; LOD1+: the deck only."""
    dk.cbox(bm, (x0, y0, z - 0.06), (x1, y1, z), GRATE, c=0.0)
    if lod:
        return
    edges = {"-y": ((x0, y0), (x1, y0)), "+y": ((x0, y1), (x1, y1)), "-x": ((x0, y0), (x0, y1)), "+x": ((x1, y0), (x1, y1))}
    up = Vector((0, 0, 1))
    for side in rails:
        a, b = (Vector((p[0], p[1], z)) for p in edges[side])
        length = (b - a).length
        n = max(1, round(length / 1.5))
        for i in range(n + 1):
            f = a + (b - a) * (i / n)
            dk.beam(bm, f, f + up * 1.0, 0.04, 0.04, rail)
        dk.beam(bm, a + up * 1.0, b + up * 1.0, 0.045, 0.045, rail)
        dk.beam(bm, a + up * 0.5, b + up * 0.5, 0.03, 0.03, rail)


def wheel(bm, centre, radius, width, sides, tread=RUBBER, body=GALV):
    """A sheave turning about X: a disc whose rim (tread) is rubber."""
    faces = lsk.lathe(bm, centre, "x", [(0.0, -width / 2), (radius, -width / 2), (radius, width / 2), (0.0, width / 2)],
                      sides, body)
    for i, f in enumerate(faces):
        if i % 3 == 1:
            dk.set_tag(bm, f, tread)
    return faces


def sheave_train(bm, x, compression, wheels=4, spacing=0.5, radius=0.2, plate=GALV, lod=0):
    """A sheave train at x carrying the cable at z = 0: wheels under (support) or over (compression) it, between two
    side plates on a rocker. Returns the rocker's z (where the hanger meets it)."""
    s = 1 if compression else -1
    cz = s * radius
    half = (wheels - 1) * spacing / 2
    rocker_z = s * (2 * radius + 0.08)
    if lod:
        dk.cbox(bm, (x - 0.08, -half - radius, min(0.0, 2 * cz)), (x + 0.08, half + radius, max(0.0, 2 * cz)), RUBBER, c=0.0)
        return rocker_z
    for i in range(wheels):
        y = -half + spacing * i
        outer = i in (0, wheels - 1)
        wheel(bm, (x, y, cz), radius, 0.1, 8 if outer else 6)
    for side in (-1, 1):
        xp = x + side * 0.075
        dk.cbox(bm, (xp - 0.012, -half - 0.12, cz - 0.07), (xp + 0.012, half + 0.12, cz + 0.07), plate, c=0.0)
    dk.cbox(bm, (x - 0.09, -half * 0.7, rocker_z - 0.05), (x + 0.09, half * 0.7, rocker_z + 0.05), plate, c=0.0)
    return rocker_z


# --- carriers ---------------------------------------------------------------------------------------------------


def grip(bm, length=0.44, tag=GALV, lod=0):
    """A fixed grip clamped round the cable at the origin: the clamp body along the line, the jaws over the cable and
    the hanger socket under it. LOD1+: one box."""
    h = length / 2
    if lod:
        dk.cbox(bm, (-0.08, -h, -0.3), (0.08, h, 0.08), tag, c=0.0)
        return
    dk.cbox(bm, (-0.07, -h, -0.1), (0.07, h, 0.06), tag, c=0.0)               # clamp body round the cable
    dk.cbox(bm, (-0.05, -h * 0.6, 0.06), (0.05, h * 0.6, 0.1), STEEL, c=0.0)   # spring jaw over the cable
    dk.cbox(bm, (-0.06, -0.08, -0.32), (0.06, 0.08, -0.1), tag, c=0.0)          # socket


def hanger(bm, points, r=0.045, tag=STEEL, lod=0):
    """The hanger arm: a round tube along `points` (6-sided; LOD1+ 3-sided)."""
    return dk.tube(bm, points, r, tag, sides=6 if lod == 0 else 3, caps=lod == 0)


def restraint_bar(bm, half, pivot, bar, foot, tag=STEEL, lod=0):
    """The restraint bar: an arm from each end of the pivot axis (`pivot` = (y, z)) to the bar (`bar` = (y, z))
    across the chair, a strut down the middle to the footrest (`foot` = (y, z)) and the footrest bar."""
    py, pz = pivot
    by, bz = bar
    fy, fz = foot
    if lod:
        dk.beam(bm, (-half, by, bz), (half, by, bz), 0.06, 0.06, tag)
        return
    for x in (-half, half):
        dk.beam(bm, (x, py, pz), (x, by, bz), 0.045, 0.045, tag)
    dk.beam(bm, (-half, by, bz), (half, by, bz), 0.045, 0.045, tag)
    dk.beam(bm, (0, by, bz), (0, fy, fz), 0.045, 0.045, tag)
    dk.beam(bm, (-half * 0.8, fy, fz), (half * 0.8, fy, fz), 0.11, 0.035, tag)
