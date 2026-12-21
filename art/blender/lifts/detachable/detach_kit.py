"""Detachable chair lift kit at the look-and-feel detail level (game-art-detail-detachable-lifts design D1-D9;
look-and-feel §7.2): terminals, bullwheels, tower pieces and chairs in every bar and cover pose for the Detachable
Quad, Six and Eight, on the foundation's detail kit (`dk`), the shared lift-station kit (`lsk`), the shared lift-line
kit (`llk`) and the fixed-grip chair lift parts (`ck`: the machine-house gable roof with its
Heavy cap). Only what is detachable-specific lives here: the long clad terminal shell with its curved roof, rail and
conveyor, the garage door, the tensioning carriage, the heavier tower heads and mast and the chairs with covers.

Run inside Blender with art/blender, art/blender/lifts, art/blender/lifts/chair and art/blender/lifts/detachable on
sys.path. Every part function returns detail-kit bmeshes; `build_detachable.py` finishes, bakes and exports them.
Cover faces carry the COVER_LAYER face flag; the build moves them into the MogulChairCover slot (the only
transparent material).

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Terminals: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  CABLE_HEIGHT (3.4 m), a groove diameter equal to the gauge and the rim 5 cm beyond. The chair rail runs level at
  RAIL_Z along the cable line from the attach/detach point TERMINAL (16 m) out to the wheel tangent and round the
  turnaround at gauge/2, so a chair's grip follows the cable line exactly and its seat (2.9 m under the grip) passes
  0.5 m above the loading zone (z = 0). Base: the line leaves towards +Y, load line at y = +2 on the up side. Top:
  the line arrives from -Y, the unloading edge at y = -2 on the up side.
- Towers: the fixed-grip kit's Tower_Foundation, Tower_MastSegment_L (1 m of the heavier mast with its ladder piece,
  stacked, never scaled, so rungs stay 0.33 m apart on any height from 6 to 25 m) and Tower_Head_{Type}_{Support|
  Compression} whose pivot is the cable point, mast socket HEAD_OFFSET (2 m) below.
- Chairs: pivot at the grip on the cable, hanging along -Z, facing +Y. Seat surface at z = -2.9. Sitting points
  are child empties SitPoint_1..n in the middle of each place.
"""
import math

from mathutils import Vector

import chair_kit as ck
import detail_kit as dk
import lift_line_kit as llk
import lift_station_kit as lsk

CABLE_HEIGHT = 3.4
GRIP_TO_SEAT = 2.9
HEAD_OFFSET = 2
SLOW = 4.0
TERMINAL = 16.0
LOAD_LINE = 2.0
UNLOAD_BEFORE = 2.0
RAIL_Z = CABLE_HEIGHT + 0.45       # the guide rail the grip's running wheels sit on
TYRE_PITCH = 1.2
EAVE = 5.6                         # top of the cladding, foot of the curved roof
SKIRT = RAIL_Z + 0.6               # the cladding stops here: rail, tyres and chairs stay visible underneath
SEAM_EVERY = 1.2
MAST_RADIUS = 0.44                 # about 1.3 x the fixed-grip mast (design D4)
MAST_SIDES = 8
MAST_FACE = MAST_RADIUS * math.cos(math.pi / MAST_SIDES)

COVER = "COVER"
COVER_LAYER = "mogul_cover"
COVER_MATERIAL = "MogulChairCover"

PAINT = ("detachable-steel", "metal")
GALV = lsk.GALV
STEEL = lsk.STEEL
RUBBER = lsk.RUBBER
CONCRETE = lsk.CONCRETE
TYRE = ("tyre", "plain")
PADDING = ("seat-padding", "fabric")
CLADDING = ("cladding", "metal")
ROOF = ("slate", "metal", True)          # dark like the chair lifts' canopy, so snow reads on it
ROOF_SLAB = ("slate", "metal")
DOOR = ("graphite", "metal")
MOTOR = ("motor-green", "metal")
LOAD_MARK = ("lift-yellow", "plain")
CARRIAGE = ("lift-yellow", "metal")
FLOOR = ("rubber", "plain")
COVER_TAG = ("cab-glass", "plain")    # the cover's own material replaces it; never a glazing swatch (no night light)

TYPES = {
    # name: gauge, seats, seat width (spec: 2.2-2.5 / 3.2-3.6 / 4.3-4.8 m), sheave wheels per train (design D4)
    "Quad": {"gauge": 5.6, "seats": 4, "width": 2.35, "wheels": 6},
    "Six": {"gauge": 6.2, "seats": 6, "width": 3.45, "wheels": 6},
    "Eight": {"gauge": 6.8, "seats": 8, "width": 4.6, "wheels": 8},
}


def cover_layer(bm):
    return bm.faces.layers.int.get(COVER_LAYER) or bm.faces.layers.int.new(COVER_LAYER)


def mark_cover(bm, faces):
    layer = cover_layer(bm)
    for f in faces:
        f[layer] = 1


# --- terminals --------------------------------------------------------------------------------------------------


def bullwheel(gauge, lod=0):
    """The turning bullwheel (a separate part the view spins): a bevelled rim with the cable groove at radius
    gauge/2 and height CABLE_HEIGHT (rim 5 cm beyond, nothing below the rim's foot), spokes and a hub."""
    bm = dk.new_bmesh()
    r = gauge / 2
    h = CABLE_HEIGHT
    if lod == 0:
        rim = [(r - 0.18, -0.12), (r + 0.03, -0.12), (r + 0.05, -0.10), (r + 0.05, -0.05), (r, 0.0),
               (r + 0.05, 0.05), (r + 0.05, 0.10), (r + 0.03, 0.12), (r - 0.18, 0.12)]
        lsk.lathe(bm, (0, 0, h), "z", rim, 32, GALV)
        lsk.lathe(bm, (0, 0, h), "z", [(0.0, -0.12), (0.42, -0.12), (0.46, -0.08), (0.46, 0.3), (0.42, 0.34),
                                       (0.0, 0.34)], 12, STEEL)
        for i in range(8):
            a = 2 * math.pi * i / 8
            d = Vector((math.cos(a), math.sin(a), 0))
            lsk.frame_member(bm, Vector((0, 0, h + 0.04)) + d * 0.44, Vector((0, 0, h + 0.04)) + d * (r - 0.17),
                             0.12, 0.18, PAINT, seams=None)
    else:
        lsk.lathe(bm, (0, 0, h), "z", [(r - 0.18, -0.12), (r + 0.05, -0.12), (r + 0.05, 0.12), (r - 0.18, 0.12)], 10, GALV)
        for a in (0.0, math.pi / 2):
            d = Vector((math.cos(a), math.sin(a), 0)) * (r - 0.17)
            dk.beam(bm, Vector((0, 0, h)) - d, Vector((0, 0, h)) + d, 0.14, 0.18, PAINT)
    return bm


def rail_path(gauge, direction, step):
    """Points (x, y) along the U rail: up straight from the attach/detach point to the tangent, the turnaround
    behind the wheel, the down straight back out. direction = +1 base (line towards +Y), -1 top."""
    r = gauge / 2
    pts = []
    n = max(2, int(TERMINAL / step))
    for i in range(n + 1):
        pts.append((r, direction * TERMINAL * (1 - i / n)))
    seg = max(8, int(math.pi * r / step))
    for i in range(1, seg):
        a = math.pi * i / seg
        pts.append((r * math.cos(a), -direction * r * math.sin(a)))
    for i in range(n + 1):
        pts.append((-r, direction * TERMINAL * i / n))
    return pts


def _rail(bm, gauge, direction, lod):
    """The guide rail as a box beam along the U, hangers up to the cross girders and, on LOD0, the conveyor tyres
    every 1.2 m just outside the grip line (left visible under the cladding skirt)."""
    pts = rail_path(gauge, direction, 2.0 if lod == 0 else 4.0)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        dk.beam(bm, (x0, y0, RAIL_Z), (x1, y1, RAIL_Z), 0.16, 0.22, PAINT)
    r = gauge / 2
    for side in (-1, 1):
        for k in range(0, 5):
            y = direction * (k * 4.0)
            dk.beam(bm, (side * r, y, RAIL_Z + 0.11), (side * r, y, 5.0), 0.1, 0.1, PAINT)
    if lod > 0:
        return
    for x, y in rail_path(gauge, direction, TYRE_PITCH):
        if abs(y) > TERMINAL - 0.3:
            continue
        on_turn = (direction > 0 and y < 0) or (direction < 0 and y > 0)
        out = 0.32
        if on_turn:
            d = math.hypot(x, y) or 1.0
            c = Vector((x + x / d * out, y + y / d * out, RAIL_Z - 0.18))
            axis = Vector((x / d, y / d, 0.0))
        else:
            c = Vector((x + (out if x > 0 else -out), y, RAIL_Z - 0.18))
            axis = Vector((1.0, 0.0, 0.0))
        dk.tube(bm, [c - axis * 0.09, c + axis * 0.09], 0.2, TYRE, sides=8)


def profile_loft(bm, profiles, ys, tag, caps=True):
    """Lofts closed (s, z) profiles (s along X) placed at the given ys along Y, each face oriented by its edge's
    outward normal in the profile plane (robust for thin curved shells, unlike centroid orientation)."""
    p0 = profiles[0]
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p0, p0[1:] + p0[:1]))
    sgn = 1.0 if area > 0 else -1.0
    rings = [[bm.verts.new((s, y, z)) for s, z in prof] for prof, y in zip(profiles, ys)]
    n = len(p0)
    faces = []
    for i in range(len(rings) - 1):
        for k in range(n):
            j = (k + 1) % n
            ds, dz = p0[j][0] - p0[k][0], p0[j][1] - p0[k][1]
            out = Vector((dz * sgn, 0.0, -ds * sgn))
            faces.append(dk._face(bm, [rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]], tag, out))
    if caps:
        d = 1.0 if ys[-1] > ys[0] else -1.0
        faces.append(dk._face(bm, list(rings[0]), tag, Vector((0, -d, 0))))
        faces.append(dk._face(bm, list(rings[-1]), tag, Vector((0, d, 0))))
    return faces


def roof_profile(half, rise, n):
    """(s, z above the eave) of a segmental arc across 2 * half with the given rise, n segments."""
    rad = (half * half + rise * rise) / (2 * rise)
    return [(s, rise - rad + math.sqrt(rad * rad - s * s)) for s in (half - 2 * half * i / n for i in range(n + 1))]


def _curved_roof(bm, c, y0, y1, lod):
    """One curved roof lofted along the terminal (design D1): a segmental arc rising 12 % of its width, 30 cm thick,
    sheet-steel fascia along both eaves. The top faces collect snow (roof slot). Returns (half, rise, z0)."""
    over = 0.45
    half = c + over
    rise = 0.12 * 2 * half
    n = 8 if lod == 0 else 3
    arc = roof_profile(half, rise, n)
    t = 0.3
    z0 = EAVE
    ring = [(s, z0 + z + t) for s, z in arc] + [(s, z0 + z) for s, z in reversed(arc)]
    steps = max(2, round((y1 - y0 + 2 * over) / 2.0)) if lod == 0 else 1
    ys = [y0 - over + (y1 - y0 + 2 * over) * i / steps for i in range(steps + 1)]
    for f in profile_loft(bm, [ring] * len(ys), ys, ROOF_SLAB):
        f.normal_update()
        if f.normal.z > 0.3 and f.calc_center_median().z > z0 + 0.25:
            dk.set_tag(bm, f, ROOF)
    if lod == 0:
        for sx in (-1, 1):
            dk.beam(bm, (sx * (half + 0.03), y0 - over, z0 + 0.05), (sx * (half + 0.03), y1 + over, z0 + 0.05), 0.06,
                    0.42, PAINT, c=0.01)
    return half, rise, z0 + t


def roof_snow_cap(bm, y0, y1, half, rise, z_top, seed, lod):
    """The Heavy cap on the curved roof (design D7): lofted on the roof's own profile CAP_T thick, ending at both
    long edges in the drooping lip of look-and-feel §8.5 (the detail kit's roof-cap nose); inner stations jittered,
    the end stations shrunk. LOD1: one loft of two stations."""
    import random
    rng = random.Random(seed)
    over = 0.45
    cap = dk.CAP_T
    n = 8 if lod == 0 else 3
    arc = roof_profile(half, rise, n)
    slope = math.atan2(arc[0][1] - arc[1][1], abs(arc[0][0] - arc[1][0]))
    cos = math.cos(slope)
    if lod == 0:
        nose = [(0.02, -0.03), (0.16, -0.13), (0.27, -0.10), (0.31, 0.05), (0.24, cap * 0.75)]
    else:
        nose = [(0.14, -0.08), (0.31, 0.1)]
    zl = z_top + arc[0][1]

    def profile(jitter):
        def lip(sgn):
            out = []
            for ds, dz in nose:
                if jitter:
                    ds += rng.uniform(-0.03, 0.05)
                    dz += rng.uniform(-0.05, 0.03)
                out.append((sgn * (half + ds), zl + dz))
            return out
        top = [(s, z_top + z + cap / cos * (0.95 if abs(s) > half - 0.01 else 1.0)) for s, z in arc]
        bottom = [(s, z_top + z) for s, z in reversed(arc)]
        return [bottom[-1], *lip(1), *top, *reversed(lip(-1)), *bottom[:-1]]

    stations = 12 if lod == 0 else 2
    profs, ys = [], []
    for i in range(stations):
        ys.append(y0 - over + (y1 - y0 + 2 * over) * i / (stations - 1))
        prof = profile(lod == 0 and 0 < i < stations - 1)
        if lod == 0 and i in (0, stations - 1):
            prof = [(s * 0.97, z_top + (z - z_top) * 0.9 - 0.06) for s, z in prof]
        profs.append(prof)
    return profile_loft(bm, profs, ys, dk.SNOW)


def _cladding_side(bm, x, y0, y1, out, lod):
    """A clad long side from the skirt to the eave: gridded sheet panels with raised seams every 1.2 m."""
    t = 0.08
    xa, xb = (x, x + out * t) if out > 0 else (x + out * t, x)
    dk.gbox(bm, (xa, y0, SKIRT), (xb, y1, EAVE), CLADDING, step=None if lod else SEAM_EVERY)
    if lod == 0:
        n = max(1, round((y1 - y0) / SEAM_EVERY))
        xs = xb if out > 0 else xa
        for i in range(1, n):
            y = y0 + (y1 - y0) * i / n
            lo, hi = (xs, xs + out * lsk.SEAM * 2) if out > 0 else (xs + out * lsk.SEAM * 2, xs)
            dk.gbox(bm, (lo, y - 0.015, SKIRT + 0.02), (hi, y + 0.015, EAVE - 0.02), CLADDING, step=None,
                    skip=("-z", "+z"))
        # a dark kick band along the skirt's foot
        dk.beam(bm, (x + out * 0.06, y0, SKIRT + 0.05), (x + out * 0.06, y1, SKIRT + 0.05), 0.08, 0.1, PAINT, c=0.01)


def _garage_door(bm, y, c, direction, lod):
    """The back wall behind the bullwheel from the ground to the eave, clad, with the panelled sectional garage door
    (decoration, design D3) at chair height plus 1 m."""
    t = 0.1
    ya, yb = (y - t, y) if direction > 0 else (y, y + t)
    face = ya if direction > 0 else yb
    out = -direction
    dw, dh = 5.2, 4.6
    # wall around the door opening (three gridded panels)
    dk.gbox(bm, (-c, ya, 0.0), (-dw / 2, yb, EAVE), CLADDING, step=None if lod else SEAM_EVERY)
    dk.gbox(bm, (dw / 2, ya, 0.0), (c, yb, EAVE), CLADDING, step=None if lod else SEAM_EVERY)
    dk.gbox(bm, (-dw / 2, ya, dh), (dw / 2, yb, EAVE), CLADDING, step=None if lod else SEAM_EVERY)
    # the door leaf set 8 cm into the opening, horizontal panel seams every 0.55 m
    d0 = face - out * 0.08
    dk.gbox(bm, (-dw / 2, min(d0, d0 - out * 0.04), 0.0), (dw / 2, max(d0, d0 - out * 0.04), dh), DOOR, step=None)
    if lod == 0:
        n = int(dh / 0.55)
        for i in range(1, n + 1):
            z = 0.55 * i
            p = d0 + out * 0.012
            dk.gbox(bm, (-dw / 2 + 0.05, min(d0, p), z - 0.02), (dw / 2 - 0.05, max(d0, p), z + 0.02), PAINT, step=None,
                    skip=("-z",))
        for sx in (-1, 1):                         # steel door frame
            x = sx * (dw / 2 + 0.06)
            dk.beam(bm, (x, face + out * 0.04, 0.0), (x, face + out * 0.04, dh + 0.12), 0.12, 0.12, PAINT, c=0.01)
        dk.beam(bm, (-dw / 2 - 0.12, face + out * 0.04, dh + 0.06), (dw / 2 + 0.12, face + out * 0.04, dh + 0.06),
                0.12, 0.12, PAINT, up=(0, 1, 0), c=0.01)


def _shell(bm, gauge, direction, seed, lod):
    """The terminal shell (design D1): concrete footings with plinths under chamfered steel posts, eave beams and
    cross girders, cladding on both long sides and the front from the skirt to the eave, the clad back wall with
    the garage door, and the curved roof over the whole rail with its Heavy cap. Returns (y0, y1, c)."""
    r = gauge / 2
    c = r + 1.6
    back = -direction * (r + 1.8)
    front = direction * (TERMINAL + 0.8)
    y0, y1 = min(back, front), max(back, front)
    posts = 5 if lod == 0 else 2
    n0 = len(bm.faces)
    for sx in (-1, 1):
        for i in range(posts):
            y = y0 + (y1 - y0) * i / (posts - 1)
            if lod == 0:
                lsk.concrete_base(bm, (sx * c - 0.35, y - 0.35, 0.0), (sx * c + 0.35, y + 0.35, 0.3), plinth_h=0.1,
                                  lod=lod)
            lsk.frame_member(bm, (sx * c, y, 0.3 if lod == 0 else 0.0), (sx * c, y, SKIRT), 0.3, 0.3, PAINT,
                             up=(0, 1, 0), seams=None, lod=lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    for sx in (-1, 1):
        lsk.frame_member(bm, (sx * c, y0, SKIRT - 0.12), (sx * c, y1, SKIRT - 0.12), 0.22, 0.24, PAINT,
                         seams=2.4, lod=lod)
        _cladding_side(bm, sx * (c + 0.15), y0, y1, sx, lod)
    if lod == 0:
        for i in range(6):
            y = y0 + 0.5 + (y1 - y0 - 1.0) * i / 5
            dk.beam(bm, (-c, y, 5.0), (c, y, 5.0), 0.2, 0.3, PAINT, c=0.015)
    # front band over the chairs' opening
    yf = front
    fa, fb = (yf, yf + direction * 0.08) if direction > 0 else (yf + direction * 0.08, yf)
    dk.gbox(bm, (-c - 0.15, fa, SKIRT), (c + 0.15, fb, EAVE), CLADDING, step=None if lod else SEAM_EVERY)
    _garage_door(bm, back, c + 0.15, direction, lod)
    half, rise, z_top = _curved_roof(bm, c + 0.15, y0, y1, lod)
    # the arched end walls between the eave line and the roof's underside, at the back and over the front band
    rad = (half * half + rise * rise) / (2 * rise)
    w = c + 0.15
    n = 8 if lod == 0 else 3
    arch = [(w - 2 * w * i / n) for i in range(n + 1)]
    for y, out in ((back, -direction), (yf, direction)):
        pts = [(s, y, EAVE + rise - rad + math.sqrt(rad * rad - s * s)) for s in arch] + [(-w, y, EAVE), (w, y, EAVE)]
        dk._poly(bm, pts, CLADDING, Vector((0, out, 0)))
    roof_snow_cap(bm, y0, y1, half, rise, z_top, seed, lod)
    return y0, y1, c


def _flat_cap(bm, cx, half, ya, yb, z, seed, lod):
    """The Heavy cap on a flat cabin roof whose top is at `z`: CAP_T thick, slightly domed, lofted along Y with the
    drooping lip of look-and-feel §8.5 over both long (X) edges; inner stations jittered, the end stations shrunk.
    LOD1: one loft of two stations."""
    import random
    rng = random.Random(seed)
    cap = dk.CAP_T
    if lod == 0:
        nose = [(0.02, -0.03), (0.16, -0.13), (0.27, -0.10), (0.31, 0.05), (0.24, cap * 0.75)]
    else:
        nose = [(0.14, -0.08), (0.31, 0.1)]

    def profile(jitter):
        def lip(sgn):
            out = []
            for ds, dz in nose:
                if jitter:
                    ds += rng.uniform(-0.03, 0.05)
                    dz += rng.uniform(-0.05, 0.03)
                out.append((cx + sgn * (half + ds), z + dz))
            return out
        top = [(cx + half, z + cap * 0.95), (cx, z + cap + 0.03), (cx - half, z + cap * 0.95)]
        return [(cx + half, z), *lip(1), *top, *reversed(lip(-1)), (cx - half, z)]

    stations = 6 if lod == 0 else 2
    profs, ys = [], []
    for i in range(stations):
        ys.append(ya + 0.05 + (yb - ya - 0.1) * i / (stations - 1))
        prof = profile(lod == 0 and 0 < i < stations - 1)
        if lod == 0 and i in (0, stations - 1):
            prof = [(cx + (s - cx) * 0.97, z + (zz - z) * 0.9 - 0.06) for s, zz in prof]
        profs.append(prof)
    return profile_loft(bm, profs, ys, dk.SNOW)


def _cabin(bm, x0, x1, y0, y1, door_side, glazed_sides, seed, lod):
    """The glazed operator cabin (design D2, look-and-feel §7.2) on its concrete base with steps at the door: steel
    walls in the cladding with raised panel seams, a glazing band 1.0-2.2 m above the floor on `glazed_sides` (dark
    cab glass of the `glass` kind, opaque, set 11 cm back, painted mullions about every metre, sill and head; never
    lit, window seed 0), the door with the lamp above it (the shared parts), a flat roof slab whose top collects snow
    with a painted fascia, its Heavy cap with the drooping lip and icicles under both long eaves. LOD1: walls, band
    glass and sill, door leaf, lamp, slab and a two-station cap."""
    a = (y0 + y1) / 2 if door_side in ("left", "right") else (x0 + x1) / 2
    n0 = len(bm.faces)
    z0 = lsk.concrete_base(bm, (x0, y0, 0.0), (x1, y1, 0.4), plinth_h=0.12, steps=[(door_side, a, 1.0)], lod=lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    wx0, wx1, wy0, wy1 = x0 + 0.1, x1 - 0.1, y0 + 0.1, y1 - 0.1
    zt = z0 + 2.6
    b0, b1 = z0 + 1.0, z0 + 2.2
    door_w, door_h = 0.9, 2.05
    gd = 0.11
    walls = {"front": (wy0, wx0, wx1), "back": (wy1, wx0, wx1), "left": (wx0, wy0, wy1), "right": (wx1, wy0, wy1)}
    for side, (pos, a0, a1) in walls.items():
        openings, bands, door_a = [], [], None
        if side == door_side:
            door_a = a1 - 0.75 if side in glazed_sides else (a0 + a1) / 2
            openings.append((door_a, door_w, z0, z0 + door_h))
        if side in glazed_sides:
            g0 = a0 + 0.25
            g1 = door_a - door_w / 2 - 0.25 if door_a is not None else a1 - 0.25
            if g1 - g0 > 0.5:
                bands.append((g0, g1))
                openings.append(((g0 + g1) / 2, g1 - g0, b0, b1))
        dk.wall(bm, side, pos, a0, a1, z0, zt, openings, CLADDING, reveal=gd, reveal_tag=PAINT, lod=lod)
        if door_a is not None:
            dk.door(bm, side, pos, door_a, z0, w=door_w, h=door_h, leaf=DOOR, frame=PAINT, handle=STEEL,
                    glass=lsk.HUT_GLASS, lod=lod)
            lsk.lamp(bm, side, pos, door_a, z0 + door_h + 0.24, lod=lod)
        p = lambda aa, zz, dd, s=side, q=pos: dk.wall_point(s, q, aa, zz, dd)
        for g0, g1 in bands:
            dk._poly(bm, [p(g0, b0, -gd), p(g1, b0, -gd), p(g1, b1, -gd), p(g0, b1, -gd)], lsk.HUT_GLASS, dk.OUT[side])
            dk.wbox(bm, side, pos, g0 - 0.06, g1 + 0.06, b0 - 0.06, b0, -gd, 0.07, PAINT, c=0.01, lod=lod)
            if lod == 0:
                n = max(1, round((g1 - g0) / 1.0))
                for i in range(1, n):
                    m = g0 + (g1 - g0) * i / n
                    dk.wbox(bm, side, pos, m - 0.03, m + 0.03, b0, b1, -gd, -gd + 0.06, PAINT)
                dk.wbox(bm, side, pos, g0 - 0.04, g1 + 0.04, b1, b1 + 0.06, 0.0, 0.03, PAINT)
        if lod == 0:
            # raised panel seams about every 1.1 m, broken around the openings
            n = max(2, round((a1 - a0) / 1.1))
            for i in range(1, n):
                m = a0 + (a1 - a0) * i / n
                cuts = sorted((b, t) for c, w, b, t in openings if abs(m - c) < w / 2 + 0.08)
                zs, z = [], z0 + 0.02
                for b, t in cuts:
                    if b - z > 0.1:
                        zs.append((z, b - 0.02))
                    z = max(z, t + 0.08)
                if zt - 0.02 - z > 0.1:
                    zs.append((z, zt - 0.02))
                for za, zb in zs:
                    dk.wbox(bm, side, pos, m - 0.015, m + 0.015, za, zb, 0.0, 0.012, CLADDING)
    if lod == 0:
        for x in (wx0, wx1):
            for y in (wy0, wy1):
                dk.cbox(bm, (x - 0.05, y - 0.05, z0), (x + 0.05, y + 0.05, zt), PAINT, c=0.01)
    # flat roof slab (top on the snow-collecting roof slot) with a painted fascia standing 3 cm proud of it
    over, t = 0.3, 0.2
    xa, xb, ya, yb = wx0 - over, wx1 + over, wy0 - over, wy1 + over
    n1 = len(bm.faces)
    dk.cbox(bm, (xa, ya, zt), (xb, yb, zt + t), ROOF_SLAB, c=0.0)
    for f in dk._since(bm, n1):
        f.normal_update()
        if f.normal.z > 0.9:
            dk.set_tag(bm, f, ROOF)
    fz0, fz1, f = zt - 0.08, zt + t + 0.03, 0.04
    if lod == 0:
        dk.cbox(bm, (xa - f, ya - f, fz0), (xa, yb + f, fz1), PAINT, c=0.0)
        dk.cbox(bm, (xb, ya - f, fz0), (xb + f, yb + f, fz1), PAINT, c=0.0)
        dk.cbox(bm, (xa, ya - f, fz0), (xb, ya, fz1), PAINT, c=0.0)
        dk.cbox(bm, (xa, yb, fz0), (xb, yb + f, fz1), PAINT, c=0.0)
    # Heavy snow: the cap with its lip over the long eaves, icicles under them
    _flat_cap(bm, (xa + xb) / 2, (xb - xa) / 2 + (f if lod == 0 else 0.0), ya, yb, zt + t, seed, lod)
    for i, x in enumerate((xa - f - 0.02, xb + f + 0.02)):
        dk.icicles(bm, (x, ya + 0.1, fz0), (x, yb - 0.1, fz0), seed=seed + i, lod=lod)


def _machine_room(bm, x0, x1, y0, y1, door_side, seed, lod):
    """The steel-clad machine room on its concrete base with steps, a service door, a louvred vent and a pitched
    roof (the chair lifts' gable roof with its Heavy cap)."""
    n0 = len(bm.faces)
    z0 = lsk.concrete_base(bm, (x0, y0, 0.0), (x1, y1, 0.4), plinth_h=0.12,
                           steps=[(door_side, (y0 + y1) / 2 if door_side in ("left", "right") else (x0 + x1) / 2, 1.0)],
                           lod=lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    lsk.housing(bm, (x0 + 0.1, y0 + 0.1, z0), (x1 - 0.1, y1 - 0.1, z0 + 3.0), CLADDING, seams_along="y", every=0.9,
                lod=lod)
    if lod == 0:
        wall = x1 - 0.1 if door_side == "right" else x0 + 0.1
        a = (y0 + y1) / 2
        dk.wbox(bm, door_side, wall, a - 0.5, a + 0.5, z0, z0 + 2.1, -0.02, 0.03, DOOR, c=0.01)
        dk.wbox(bm, door_side, wall, a + 0.3, a + 0.4, z0 + 0.95, z0 + 1.05, 0.03, 0.08, STEEL)
        for side, pos in (("front", y0 + 0.1), ("back", y1 - 0.1)):
            xm = (x0 + x1) / 2
            dk.wbox(bm, side, pos, xm - 0.5, xm + 0.5, z0 + 1.9, z0 + 2.5, -0.01, 0.03, ("graphite", "louvre"), c=0.0)
    ck.gable_roof(bm, (x0 + x1) / 2, (y0 + y1) / 2, y1 - y0 - 0.2, x1 - x0 - 0.2, z0 + 3.0, along="y", pitch=24.0,
                  over=0.35, tag=ROOF, fascia=PAINT, snow_seed=seed, lod=lod)


def _drive(bm, gauge, lod):
    """Wheel shaft, gearbox housing and the motor lying along the line on a bed under the roof."""
    r = gauge / 2
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, CABLE_HEIGHT + 0.34), (0.2, CABLE_HEIGHT + 0.34), (0.2, 5.15),
                                   (0.0, 5.15)], 8 if lod == 0 else 4, STEEL)
    lsk.housing(bm, (-0.7, -0.7, 5.15), (0.7, 0.7, 5.9), CLADDING, seams_along="x", every=0.7, lod=lod)
    m0, m1 = -(r + 1.2), -0.7
    if lod == 0:
        prof = [(0.0, m0), (0.42, m0)]
        for k in range(5):
            yc = m0 + (m1 - m0) * (0.15 + 0.17 * k)
            prof += [(0.42, yc - 0.035), (0.47, yc - 0.035), (0.47, yc + 0.035), (0.42, yc + 0.035)]
        prof += [(0.42, m1), (0.0, m1)]
        lsk.lathe(bm, (0, 0, 5.55), "y", prof, 14, MOTOR)
        dk.cbox(bm, (-0.6, m0, 5.08), (0.6, m1, 5.14), PAINT, c=0.0)


def _tensioner(bm, gauge, lod):
    """Tensioning carriage (top terminal): two rails under the roof behind the wheel, the yellow carriage over the
    shaft, the hydraulic ram to its concrete anchor."""
    r = gauge / 2
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, CABLE_HEIGHT + 0.34), (0.2, CABLE_HEIGHT + 0.34), (0.2, 5.2),
                                   (0.0, 5.2)], 8 if lod == 0 else 4, STEEL)
    for x in (-0.9, 0.9):
        lsk.frame_member(bm, (x, -1.2, 5.08), (x, r + 1.4, 5.08), 0.22, 0.26, PAINT, seams=None, lod=lod)
    lsk.housing(bm, (-1.2, -0.9, 5.2), (1.2, 0.9, 5.75), CARRIAGE, seams_along="x", every=0.8, lod=lod)
    dk.cbox(bm, (-0.8, r + 0.6, 5.1), (0.8, r + 1.5, 5.9), CONCRETE, c=0.03, lod=lod)
    if lod == 0:
        lsk.lathe(bm, (0, 0, 5.47), "y", [(0.0, 0.9), (0.15, 0.9), (0.15, 2.0), (0.1, 2.0), (0.1, r + 0.6),
                                          (0.0, r + 0.6)], 10, CARRIAGE)
        for x in (-0.9, 0.9):
            for y in (-0.6, 0.6):
                dk.tube(bm, [(x - 0.07, y, 5.08 + 0.13), (x + 0.07, y, 5.08 + 0.13)], 0.1, RUBBER, sides=6)


def base_terminal(gauge, lod=0):
    """Drive terminal (design D1-D3): the clad shell with its curved roof over the rail and conveyor, the drive
    under the roof, the machine room on the down side, the loading zone on the up side with its load line 2 m past
    the tangent and railings, maze barriers leading to it, the glazed operator cabin facing the loading zone, the
    garage door in the back wall and the lift sign. Returns (body, sign)."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    y0, y1, c = _shell(bm, gauge, 1, 61, lod)
    _rail(bm, gauge, 1, lod)
    _drive(bm, gauge, lod)
    _machine_room(bm, -(c + 5.0), -(c + 0.6), y0 - 1.5, y0 + 5.5, "left", 67, lod)
    # loading zone: concrete deck, rubber mat and the load line under the up rail
    dk.gbox(bm, (r - 1.6, -1.2, -0.3), (r + 1.6, 7.0, 0.0), CONCRETE, step=None if lod else dk.GRID_STEP, skip=("-z",))
    dk.cbox(bm, (r - 1.4, -0.8, 0.0), (r + 1.4, 6.6, 0.01), FLOOR, c=0.0)
    if lod == 0:
        dk.cbox(bm, (r - 1.4, LOAD_LINE - 0.07, 0.01), (r + 1.4, LOAD_LINE + 0.07, 0.02), LOAD_MARK, c=0.0)
    lsk.railing(bm, (r + 1.7, 3.2, 0.0), (r + 1.7, 6.8, 0.0), lod=lod)
    lsk.railing(bm, (r - 1.7, 1.2, 0.0), (r - 1.7, 6.8, 0.0), lod=lod)
    # the maze on the up side, its exit next to the loading zone's entry
    lsk.maze(bm, r + 1.9, r + 7.6, -4.2, 3, lane_w=0.95, open_end="x0", lod=lod)
    _cabin(bm, r + 2.4, r + 5.2, -0.6, 2.8, "right", ("left", "front", "back"), 71, lod)
    if lod == 0:
        lsk.lift_sign(bm, sign, r + 4.6, -4.9, lod=lod)
    else:
        dk.cbox(bm, (r + 4.1, -4.9, 1.6), (r + 5.1, -4.85, 2.3), lsk.SIGN_BOARD, c=0.0)
    lsk.unlit(bm)
    return bm, sign


def top_terminal(gauge, lod=0):
    """Return terminal (design D1-D3): the same shell, roof, rail and conveyor, the tensioning carriage under the
    roof, the unloading deck on the up side to its edge UNLOAD_BEFORE before the tangent and the ramp falling away
    from the line with railings, the glazed operator cabin on the down side facing the ramp, the garage door and the
    lift sign. Returns (body, sign)."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    _, _, c = _shell(bm, gauge, -1, 79, lod)
    _rail(bm, gauge, -1, lod)
    _tensioner(bm, gauge, lod)
    edge = -UNLOAD_BEFORE
    ya = edge - 3.6
    dk.gbox(bm, (r - 1.4, ya, -0.6), (r + 1.4, edge, 0.0), lsk.DECK, step=None if lod else dk.GRID_STEP, skip=("-z",))
    if lod == 0:
        dk.cbox(bm, (r - 1.4, edge - 0.07, 0.0), (r + 1.4, edge + 0.07, 0.012), LOAD_MARK, c=0.0)
        dk.cbox(bm, (r - 1.7, ya - 0.2, -0.6), (r - 1.4, edge + 0.3, 0.08), CONCRETE, c=0.02)
        dk.cbox(bm, (r - 1.4, ya - 0.2, -0.6), (r + 1.4, ya, 0.08), CONCRETE, c=0.02)
    x0, x1 = r + 1.4, r + 6.6
    zr = -1.3
    ang = math.atan2(-zr, x1 - x0)
    dk.beam(bm, (x0, (ya + edge) / 2, -0.04), (x1, (ya + edge) / 2, zr - 0.04), edge - ya, 0.08, lsk.DECK,
            up=Vector((math.sin(ang), 0, math.cos(ang))), lod=lod)
    for y, out in ((ya, -1), (edge, 1)):
        dk._poly(bm, [(x0, y, -0.6), (x1, y, zr - 0.6), (x1, y, zr - 0.08), (x0, y, -0.08)], lsk.TRIM, Vector((0, out, 0)))
        lsk.railing(bm, (x0, y - out * 0.05, 0.0), (x1, y - out * 0.05, zr), lod=lod)
    lsk.railing(bm, (r - 1.5, ya - 0.05, 0.0), (x0, ya - 0.05, 0.0), lod=lod)
    _cabin(bm, -(c + 3.4), -(c + 0.6), -4.2, -0.8, "front", ("left", "right", "front", "back"), 83, lod)
    if lod == 0:
        lsk.lift_sign(bm, sign, -(c + 2.0), -7.0, lod=lod)
    else:
        dk.cbox(bm, (-(c + 2.5), -7.0, 1.6), (-(c + 1.5), -6.95, 2.3), lsk.SIGN_BOARD, c=0.0)
    lsk.unlit(bm)
    return bm, sign


# --- towers -----------------------------------------------------------------------------------------------------


def tower_mast_segment_l(lod=0):
    """1 m of the heavier mast (8-sided, about 1.3 x the fixed-grip mast, never scaled) with its ladder piece at the
    -Y face: stacked from the foundation up, so every height from 6 to 25 m keeps the 0.33 m rung spacing."""
    bm = dk.new_bmesh()
    llk.mast_segment(bm, MAST_RADIUS, 1.0, PAINT, sides=MAST_SIDES, lod=lod)
    llk.ladder(bm, (0, -MAST_FACE, 0), 1.0, lod=lod)
    return bm


def _train(bm, x, compression, wheels, spacing=0.46, radius=0.2, lod=0):
    """A sheave train at x carrying the cable at z = 0 (the line kit's train, wheel count per type): outer wheels
    8-sided, inner 6-sided, side plates and the rocker. Returns the rocker's z."""
    if lod or wheels == 4:
        return llk.sheave_train(bm, x, compression, wheels=wheels, spacing=spacing, radius=radius, lod=lod)
    s = 1 if compression else -1
    cz = s * radius
    half = (wheels - 1) * spacing / 2
    rocker_z = s * (2 * radius + 0.08)
    for i in range(wheels):
        y = -half + spacing * i
        llk.wheel(bm, (x, y, cz), radius, 0.1, 8 if i in (0, wheels - 1) else 6)
    for side in (-1, 1):
        xp = x + side * 0.075
        dk.cbox(bm, (xp - 0.012, -half - 0.12, cz - 0.07), (xp + 0.012, half + 0.12, cz + 0.07), GALV, c=0.0)
    # two rockers carrying the wheel pairs and the main rocker over them
    for sy in (-1, 1):
        dk.cbox(bm, (x - 0.09, sy * half * 0.5 - half * 0.45, rocker_z - 0.04),
                (x + 0.09, sy * half * 0.5 + half * 0.45, rocker_z + 0.04), GALV, c=0.0)
    dk.cbox(bm, (x - 0.1, -half * 0.6, rocker_z + s * 0.04), (x + 0.1, half * 0.6, rocker_z + s * 0.12), GALV, c=0.0)
    return rocker_z + s * 0.08


def tower_head(gauge, compression, wheels, lod=0):
    """Sleeve over the mast top, the heavier crossarm at the type's gauge, a sheave train of `wheels` wheels under
    (support) or over (compression) each cable at x = +-gauge/2 on its hanger, and the work platform with its
    railing under the crossarm, reached by the ladder. Pivot = cable point."""
    bm = dk.new_bmesh()
    r = gauge / 2
    arm = -1.25 if not compression else 1.25
    llk.sleeve(bm, -HEAD_OFFSET - 0.25, arm, MAST_RADIUS + 0.04, 0.34, PAINT, lod=lod)
    lsk.frame_member(bm, (-(r + 0.5), 0, arm), (r + 0.5, 0, arm), 0.42, 0.5, PAINT, seams=None, lod=lod)
    for sx in (-1, 1):
        x = sx * r
        rocker = _train(bm, x, compression, wheels, lod=lod)
        dk.beam(bm, (x, 0, arm), (x, 0, rocker), 0.16, 0.16, PAINT, lod=lod)
    pz = -2.05 if not compression else -1.35
    if lod == 0:
        llk.work_platform(bm, -(r + 0.3), r + 0.3, -1.1, -0.4, pz, rail=PAINT, lod=lod)
        for x in (-(r * 0.6), r * 0.6):
            dk.beam(bm, (x, -0.4, pz - 0.06), (x * 0.25, 0, arm if not compression else pz - 0.5), 0.08, 0.08, PAINT)
    else:
        dk.cbox(bm, (-(r + 0.3), -1.1, pz - 0.06), (r + 0.3, -0.4, pz), llk.GRATE, c=0.0)
    return bm


# --- chairs -----------------------------------------------------------------------------------------------------


def sitting_points(width, seats):
    """Middle of each place on the seat surface, in the chair frame (grip at the origin, facing +Y)."""
    return [(-width / 2 + width / seats * (i + 0.5), 0.02, -GRIP_TO_SEAT) for i in range(seats)]


HOOD_PIVOT = (-0.42, 0.62)       # (y, z above the seat): the backrest top, where the hood hinges
HOOD_RADIUS = 1.42
HOOD_SPAN = 118.0                # degrees of arc the hood covers
HOOD_OPEN_FROM = 72.0            # open: from 72° (just over the riders' heads) back to 190°
HOOD_CLOSED_FROM = -46.0         # closed: from the footrest (-46°) up to 72°


def _hood(bm, width, closed, lod):
    """The weather cover (design D6): a smoked shell across the whole chair (8 cm wider each side), hinged at the
    backrest top, with side panels; closed it comes down in front of the riders to the footrest, open it lies above
    and behind the backrest. The glass is flagged for the COVER submesh; a steel frame (edge tubes along both sides,
    the free edge and two ribs) moves with it."""
    cover_layer(bm)                   # before the faces: a new layer invalidates face references
    s = -GRIP_TO_SEAT
    py, pz = HOOD_PIVOT[0], s + HOOD_PIVOT[1]
    half = width / 2 + 0.08
    start = HOOD_CLOSED_FROM if closed else HOOD_OPEN_FROM
    n = 6 if lod == 0 else 2
    arc = [(py + HOOD_RADIUS * math.cos(math.radians(start + HOOD_SPAN * i / n)),
            pz + HOOD_RADIUS * math.sin(math.radians(start + HOOD_SPAN * i / n))) for i in range(n + 1)]
    glass = []
    for (y0, z0), (y1, z1) in zip(arc, arc[1:]):
        glass.append(dk._poly(bm, [(-half, y0, z0), (half, y0, z0), (half, y1, z1), (-half, y1, z1)], COVER_TAG))
    if lod == 0:
        for x in (-half, half):
            for (y0, z0), (y1, z1) in zip(arc, arc[1:]):
                glass.append(dk._poly(bm, [(x, py, pz), (x, y0, z0), (x, y1, z1)], COVER_TAG, Vector((x, 0, 0))))
    mark_cover(bm, glass)
    if lod > 0:
        return
    # the frame: 4-sided tubes along both arcs, a bar along the free edge and two ribs across
    for x in (-half - 0.02, half + 0.02):
        dk.tube(bm, [(x, y, z) for y, z in arc], 0.02, PAINT, sides=4, caps=False)
    y, z = arc[0] if closed else arc[-1]
    dk.beam(bm, (-half - 0.02, y, z), (half + 0.02, y, z), 0.05, 0.05, PAINT)
    for i in (n // 3, 2 * n // 3):
        y, z = arc[i]
        dk.beam(bm, (-half, y, z), (half, y, z), 0.035, 0.035, PAINT)


def chair(width, seats, bar_down, cover=None, lod=0):
    """A detachable chair (design D5, D6): the grip with its running wheels on top for the station rail, the hanger,
    seat frame, a seat cushion (bevelled) and a backrest cushion per place with a gap between places, armrests at
    both ends, the restraint bar with its padded tube and the footrest up or down, and optionally the framed cover
    open or closed (cover = None, "open" or "closed")."""
    bm = dk.new_bmesh()
    s = -GRIP_TO_SEAT
    half = width / 2
    if bar_down:
        bar, foot = (0.45, s + 0.4), (0.6, s - 0.45)
    else:
        bar, foot = (-0.3, s + 1.42), (-0.05, s + 1.72)
    if lod > 0:
        dk.beam(bm, (0, 0, 0.05), (0, -0.45, s + 0.7), 0.12, 0.12, PAINT)
        dk.cbox(bm, (-half, -0.3, s - 0.1), (half, 0.3, s), PADDING, c=0.0)
        dk.cbox(bm, (-half, -0.5, s + 0.02), (half, -0.36, s + 0.68), PADDING, c=0.0)
        dk.beam(bm, (-half, bar[0], bar[1]), (half, bar[0], bar[1]), 0.08, 0.08, PAINT)
        if cover:
            _hood(bm, width, cover == "closed", lod)
        return bm
    # detachable grip: the clamp on the cable, a carriage over it with two running wheels for the station rail
    llk.grip(bm, length=0.5)
    dk.cbox(bm, (-0.06, -0.3, 0.1), (0.06, 0.3, 0.17), GALV, c=0.0)
    for y in (-0.22, 0.22):
        dk.tube(bm, [(-0.06, y, 0.25), (0.06, y, 0.25), ], 0.12, TYRE, sides=6)
    llk.hanger(bm, [(0, 0, -0.3), (0, -0.06, s + 1.05), (0, -0.48, s + 0.62)], r=0.055, tag=PAINT)
    # seat frame: the cross tube behind the backrest, side frames under the seat
    dk.beam(bm, (-half - 0.05, -0.48, s + 0.62), (half + 0.05, -0.48, s + 0.62), 0.08, 0.08, PAINT)
    for x in (-half - 0.05, half + 0.05):
        dk.beam(bm, (x, -0.48, s + 0.62), (x, -0.36, s - 0.12), 0.05, 0.05, PAINT)
        dk.beam(bm, (x, -0.36, s - 0.12), (x, 0.3, s - 0.12), 0.05, 0.05, PAINT)
    gap = 0.04
    place = width / seats
    for i in range(seats):
        x0 = -half + place * i + gap / 2
        x1 = x0 + place - gap
        dk.cbox(bm, (x0, -0.3, s - 0.08), (x1, 0.3, s), PADDING, c=0.02)              # seat cushion, 8 cm
        dk.beam(bm, (x0, -0.43, s + 0.36), (x1, -0.43, s + 0.36), 0.08, 0.6, PADDING, up=(0, -0.12, 1.0))
    for x in (-half - 0.05, half + 0.05):
        dk.beam(bm, (x, -0.46, s + 0.3), (x, 0.24, s + 0.26), 0.06, 0.06, PAINT)      # armrest
        dk.beam(bm, (x, 0.24, s + 0.26), (x, 0.28, s - 0.12), 0.04, 0.04, PAINT)
    llk.restraint_bar(bm, half + 0.06, (-0.48, s + 0.62), bar, foot, PAINT, lod=0)
    dk.tube(bm, [(-half * 0.9, bar[0], bar[1]), (half * 0.9, bar[0], bar[1])], 0.05, PADDING, sides=6)
    if cover:
        _hood(bm, width, cover == "closed", lod)
    return bm


POSES = {
    # part name: (bar down, cover)
    "Chair_BarUp": (False, None),
    "Chair_BarDown": (True, None),
    "Chair_BarUp_CoverOpen": (False, "open"),
    "Chair_BarDown_CoverOpen": (True, "open"),
    "Chair_BarDown_CoverClosed": (True, "closed"),
    "Chair_BarUp_CoverClosed": (False, "closed"),
}
