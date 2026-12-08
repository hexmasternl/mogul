"""Gondola kit (game-play-gondola-lift design §8, specs/gondola-models): base, top and mid-stations, bullwheels, tower
pieces and cabins with sliding doors for the Gondola 8 ("Eight") and Gondola 10 ("Ten").

Run inside Blender with art/blender, art/blender/lifts/tow, art/blender/lifts/chair and art/blender/lifts/gondola on
sys.path. Every part function returns (bmesh, tags): each face's look is a palette swatch name, ROOF for the
snow-collecting roof slot (MogulRoofSlate), WINDOW for the shared tinted see-through window slot (MogulCabinGlass) or
BODY for the cabin body below the windows (MogulCabinBody, remapped to the palette in Unity; its own submesh so the view
can point it at any of the six cabin colour swatches without another mesh or material).

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the station ground (z = 0) under the bullwheel axis (the hall centre for the mid-station). The
  bullwheel is horizontal with its cable groove at CABLE_HEIGHT (4.6 m) and a diameter equal to the gauge. The cabin
  rail runs level along the cable line from the detach/attach point TERMINAL (26 m) out to the wheel tangent and round
  the turnaround at gauge/2, so a cabin's grip follows the cable line exactly and its floor (3.6 m under the grip)
  passes level with the platforms (1.0 m). Base: the line leaves towards +Y; top: the line arrives from -Y; the
  mid-station rails run straight through on both sides from y = -26 to +26 (GondolaTrackLayout.MidHalfLength).
- Towers: Tower_Foundation (concrete block, ground), Tower_MastSegment (1 m of tube with its ladder, stacked, never
  scaled) and TowerHead_{Support|Compression} per type whose pivot is the cable point, mast socket 2 m below.
- Cabins: pivot at the grip on the cable, hanging along -Z, facing +Y; doors on +X (outward on both sides of the
  line once the down-side cabins are turned round). Floor at z = -3.6. Sitting points SitPoint_1..n on the benches.
"""
import math

import bmesh
from mathutils import Vector

import chair_kit as ck
from tow_kit import ROOF, beam, box, cylinder, hexa, ring

CABLE_HEIGHT = 4.6            # GondolaLiftCatalogue.StationCableHeight
GRIP_TO_FLOOR = 3.6           # GondolaLiftCatalogue.GripToFloor
PLATFORM = CABLE_HEIGHT - GRIP_TO_FLOOR   # 1.0, GondolaLiftCatalogue.PlatformHeight
HEAD_OFFSET = 2
SLOW = 8.0                    # GondolaTrackLayout.SlowZone
TERMINAL = 26.0               # GondolaTrackLayout.TerminalLength
MID_HALF = 26.0               # GondolaTrackLayout.MidHalfLength
RAIL_Z = CABLE_HEIGHT + 0.45  # the station rail the grip's running wheels follow
TYRE_PITCH = 1.2
EAVE = 7.8                    # hall eave height
GAP = 0.08                    # platform edge to the cabin wall

WINDOW = "WINDOW"
WINDOW_MATERIAL = "MogulCabinGlass"
BODY = "BODY"
BODY_MATERIAL = "MogulCabinBody"

RAIL = "detachable-steel"     # the cabin rail (and only the rail) in the stations
STEEL = "steel"
TYRE = "tyre"
CLADDING = "cladding"
PLATFORM_TOP = "stone"

# Six cabin colours in GondolaCabinColours order (Red, Blue, Green, Yellow, White, Graphite); BODY faces sit on the first.
CABIN_COLOURS = ("signal-red", "rental-blue", "cabin-green", "lift-yellow", "snow", "graphite")

TYPES = {
    # name: gauge (= bullwheel diameter), seats, cabin width across the line (spec 1.9-2.2 / 2.2-2.5 m), depth
    "Eight": {"gauge": 6.4, "seats": 8, "width": 2.05, "depth": 2.0},
    "Ten": {"gauge": 7.0, "seats": 10, "width": 2.4, "depth": 2.0},
}


def hall_half_width(spec):
    return spec["gauge"] / 2 + spec["width"] / 2 + GAP + 3.2


# --- small pieces -------------------------------------------------------------------------------------------------


def quad(bm, tags, pts, swatch, two_sided=False):
    return ck._quad(bm, tags, pts, swatch, two_sided)


def tyre(bm, tags, centre, axis, r=0.2, w=0.12, seg=6):
    """A conveyor tyre: an open cylinder of radius r and width w around a horizontal axis through centre."""
    ax = Vector((axis[0], axis[1], 0.0)).normalized()
    up = Vector((0.0, 0.0, 1.0))
    side = ax.cross(up)
    c = Vector(centre)
    lo, hi = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        d = (side * math.cos(a) + up * math.sin(a)) * r
        lo.append(bm.verts.new(c + d - ax * (w / 2)))
        hi.append(bm.verts.new(c + d + ax * (w / 2)))
    faces = [bm.faces.new((lo[i], lo[(i + 1) % seg], hi[(i + 1) % seg], hi[i])) for i in range(seg)]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        tags[f] = TYRE


def ngon(bm, tags, pts, swatch, up=True):
    """A flat polygon facing +Z (up) or -Z."""
    vs = [bm.verts.new(p) for p in (pts if up else list(reversed(pts)))]
    f = bm.faces.new(vs)
    f.normal_update()
    if (f.normal.z < 0) == up:
        f.normal_flip()
    tags[f] = swatch
    return f


# --- rails ----------------------------------------------------------------------------------------------------------


def terminal_path(r, direction, step):
    """(x, y, inboard) along the U rail: the up straight from the detach point in to the wheel tangent, the turnaround
    behind the wheel, the down straight back out. direction = +1 base (line towards +Y), -1 top."""
    pts = []
    n = max(2, int(round(TERMINAL / step)))
    for i in range(n + 1):
        pts.append((r, direction * TERMINAL * (1 - i / n), (-1.0, 0.0)))
    seg = max(6, int(math.pi * r / step))
    for i in range(1, seg):
        a = math.pi * i / seg
        pts.append((r * math.cos(a), -direction * r * math.sin(a), (-math.cos(a), direction * math.sin(a))))
    for i in range(n + 1):
        pts.append((-r, direction * TERMINAL * i / n, (1.0, 0.0)))
    return pts


def straight_path(x, y0, y1, step):
    n = max(2, int(round(abs(y1 - y0) / step)))
    inboard = (-1.0, 0.0) if x > 0 else (1.0, 0.0)
    return [(x, y0 + (y1 - y0) * i / n, inboard) for i in range(n + 1)]


def resample(pts, pitch):
    """Points every `pitch` metres along a polyline of (x, y, inboard)."""
    out, carry = [], 0.0
    for (x0, y0, i0), (x1, y1, _) in zip(pts, pts[1:]):
        seg = math.hypot(x1 - x0, y1 - y0)
        s = carry
        while s < seg:
            t = s / seg
            out.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, i0))
            s += pitch
        carry = s - seg
    return out


def rail(bm, tags, path, lod, girder_z, tyre_limit=None, hanger_every=4.0):
    """The cabin rail along a path at RAIL_Z, with conveyor tyres every 1.2 m just inboard under it and hangers up to
    the roof girders (LOD0)."""
    for (x0, y0, _), (x1, y1, _) in zip(path, path[1:]):
        beam(bm, tags, (x0, y0, RAIL_Z), (x1, y1, RAIL_Z), 0.16, RAIL, 0.22)
    if lod > 0:
        return
    for x, y, (ix, iy) in resample(path, TYRE_PITCH)[1:]:
        if tyre_limit is not None and abs(y) > tyre_limit:
            continue
        tyre(bm, tags, (x + ix * 0.3, y + iy * 0.3, RAIL_Z - 0.26), (ix, iy))
    for x, y, (ix, iy) in resample(path, hanger_every):
        beam(bm, tags, (x + ix * 0.05, y + iy * 0.05, RAIL_Z + 0.11), (x + ix * 0.05, y + iy * 0.05, girder_z), 0.1, "galvanised")


# --- hall -----------------------------------------------------------------------------------------------------------


def _cut(y0, y1, doors):
    """Splits [y0, y1] into ('wall', a, b) and ('door', a, b, sign) pieces."""
    pieces, at = [], y0
    for a, b, sign in sorted(doors):
        if a > at:
            pieces.append(("wall", at, a))
        pieces.append(("door", a, b, sign))
        at = b
    if at < y1:
        pieces.append(("wall", at, y1))
    return pieces


def _stairs(bm, tags, x, side, ya, yb, lod):
    """A landing at platform height outside a door and three steps down to the ground, away from the wall."""
    box(bm, tags, (x, ya, -0.4), (x + side * 1.2, yb, PLATFORM), "concrete", top=PLATFORM_TOP)
    for i in range(1, 4):
        h = PLATFORM * (4 - i) / 4
        x0 = x + side * (1.2 + 0.35 * (i - 1))
        box(bm, tags, (x0, ya, -0.4), (x0 + side * 0.35, yb, h), "concrete", top=PLATFORM_TOP)
    if lod == 0:
        for y in (ya + 0.05, yb - 0.05):
            beam(bm, tags, (x + side * 1.2, y, PLATFORM + 0.95), (x + side * 2.25, y, 0.95), 0.06, "galvanised")
            beam(bm, tags, (x + side * 2.25, y, 0.0), (x + side * 2.25, y, 0.95), 0.06, "galvanised")


def side_wall(bm, tags, x, side, y0, y1, doors, lod, eave=EAVE):
    """A hall side wall at x, facing side (+1/-1): concrete plinth, a glazed band (WINDOW) and a cladding fascia under the
    eave; doors are openings at platform height with a frame, a sign above (its swatch) and stairs outside."""
    top = eave - 1.4
    for piece in _cut(y0, y1, doors):
        a, b = piece[1], piece[2]
        if piece[0] == "wall":
            box(bm, tags, (x - 0.12, a, 0.0), (x + 0.12, b, 1.2), "concrete")
            quad(bm, tags, [(x + side * 0.02, a, 1.2), (x + side * 0.02, b, 1.2), (x + side * 0.02, b, top), (x + side * 0.02, a, top)][::side], WINDOW)
            continue
        sign = piece[3]
        box(bm, tags, (x - 0.12, a, 0.0), (x + 0.12, b, PLATFORM - 0.02), "concrete")
        box(bm, tags, (x - 0.14, a, 3.3), (x + 0.14, b, 3.5), STEEL)
        quad(bm, tags, [(x + side * 0.02, a, 3.5), (x + side * 0.02, b, 3.5), (x + side * 0.02, b, top), (x + side * 0.02, a, top)][::side], WINDOW)
        box(bm, tags, (x + side * 0.14, a + 0.3, 3.6), (x + side * 0.26, b - 0.3, 4.2), sign)
        if lod == 0:
            for y in (a, b):
                beam(bm, tags, (x, y, PLATFORM), (x, y, 3.3), 0.16, STEEL)
        _stairs(bm, tags, x + side * 0.12, side, a, b, lod)
    box(bm, tags, (x - 0.16, y0, top), (x + 0.16, y1, eave), CLADDING)
    if lod == 0:
        n = max(2, int(math.ceil((y1 - y0) / 6.5)) + 1)
        for i in range(n):
            y = y0 + (y1 - y0) * i / (n - 1)
            beam(bm, tags, (x - side * 0.2, y, 0.0), (x - side * 0.2, y, top), 0.3, STEEL)


def end_wall(bm, tags, x0, x1, y, outward, open_end, lod, eave=EAVE):
    """A hall end: open (a deep header over the cabin opening) or closed like the side walls (no doors)."""
    top = eave - 1.4
    if open_end:
        box(bm, tags, (x0, y - 0.25, 6.2), (x1, y + 0.25, eave), CLADDING)
        if lod == 0:
            box(bm, tags, (x0, y - 0.3, 6.1), (x1, y + 0.3, 6.25), STEEL)
        return
    box(bm, tags, (x0, y - 0.12, 0.0), (x1, y + 0.12, 1.2), "concrete")
    pts = [(x0, y + outward * 0.02, 1.2), (x1, y + outward * 0.02, 1.2), (x1, y + outward * 0.02, top), (x0, y + outward * 0.02, top)]
    quad(bm, tags, pts if outward < 0 else pts[::-1], WINDOW)
    box(bm, tags, (x0, y - 0.16, top), (x1, y + 0.16, eave), CLADDING)


def barrel_roof(bm, tags, x0, x1, y0, y1, lod, over=0.5, t=0.22):
    """A shallow barrel roof (ROOF) along Y over the hall, and its curved gable ends (cladding) at both ends."""
    cx, half = (x0 + x1) / 2, (x1 - x0) / 2 + over
    rise = 0.2 * (x1 - x0)
    n = 8 if lod == 0 else 4

    def z(x):
        return EAVE + rise * (1 - ((x - cx) / half) ** 2)

    xs = [cx - half + 2 * half * i / n for i in range(n + 1)]
    ya, yb = y0 - over, y1 + over
    for xa, xb in zip(xs, xs[1:]):
        za, zb = z(xa), z(xb)
        hexa(bm, tags, [(xa, ya, za), (xb, ya, zb), (xb, yb, zb), (xa, yb, za),
                        (xa, ya, za + t), (xb, ya, zb + t), (xb, yb, zb + t), (xa, yb, za + t)], ROOF)
    gx = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    for y, outward in ((y0, -1), (y1, 1)):
        # The curved gable from the fascia top on one side, along the roof's underside, down to the other side.
        pts = [(x0, y, EAVE - 0.2)] + [(x, y, z(x)) for x in gx] + [(x1, y, EAVE - 0.2)]
        vs = [bm.verts.new(p) for p in pts]
        f = bm.faces.new(vs)
        f.normal_update()
        if f.normal.y * outward < 0:
            f.normal_flip()
        tags[f] = CLADDING
        if lod == 0:
            back = bm.faces.new([bm.verts.new(p) for p in reversed(pts)])
            back.normal_update()
            if back.normal.y * outward > 0:
                back.normal_flip()
            tags[back] = CLADDING
    if lod == 0:
        # Roof girders across the hall.
        n_g = max(2, int(math.ceil((y1 - y0) / 5.0)) + 1)
        for i in range(n_g):
            y = y0 + 0.3 + (y1 - y0 - 0.6) * i / (n_g - 1)
            beam(bm, tags, (x0, y, EAVE - 0.5), (x1, y, EAVE - 0.5), 0.25, STEEL, 0.4)


def hall(bm, tags, c, y0, y1, open_y0, open_y1, doors, lod):
    """The enclosed hall: side walls at x = +-c with their doors {+1: [...], -1: [...]}, ends, barrel roof."""
    side_wall(bm, tags, c, 1, y0, y1, doors.get(1, []), lod)
    side_wall(bm, tags, -c, -1, y0, y1, doors.get(-1, []), lod)
    end_wall(bm, tags, -c, c, y0, -1, open_y0, lod)
    end_wall(bm, tags, -c, c, y1, 1, open_y1, lod)
    barrel_roof(bm, tags, -c - 0.16, c + 0.16, y0, y1, lod)


GARAGE_EAVE = 7.0


def garage(bm, tags, c, y0, y1, lod):
    """The base station's cabin garage behind the hall: lower glazed walls and a flat roof with a parapet (ROOF), open
    to the hall at y1. Its roof line is what tells the base station apart from above."""
    e = GARAGE_EAVE
    side_wall(bm, tags, c, 1, y0, y1, [], lod, eave=e)
    side_wall(bm, tags, -c, -1, y0, y1, [], lod, eave=e)
    end_wall(bm, tags, -c, c, y0, -1, False, lod, eave=e)
    box(bm, tags, (-c - 0.3, y0 - 0.3, e), (c + 0.3, y1, e + 0.25), ROOF)
    if lod == 0:
        for x0, x1, ya, yb in ((-c - 0.3, -c, y0 - 0.3, y1), (c, c + 0.3, y0 - 0.3, y1), (-c, c, y0 - 0.3, y0)):
            box(bm, tags, (x0, ya, e + 0.25), (x1, yb, e + 0.6), CLADDING)
        n = max(2, int(math.ceil((y1 - y0) / 5.0)) + 1)
        for i in range(n):
            y = y0 + 0.3 + (y1 - y0 - 0.6) * i / (n - 1)
            beam(bm, tags, (-c, y, e - 0.4), (c, y, e - 0.4), 0.22, STEEL, 0.35)


def lantern(bm, tags, x0, x1, y0, y1, z0, lod):
    """A glazed lantern on the roof ridge (the mid-station's control room): cladding base, windows, flat ROOF top."""
    box(bm, tags, (x0, y0, z0), (x1, y1, z0 + 1.0), CLADDING)
    zt = z0 + 2.4
    if lod == 0:
        for (xa, ya), (xb, yb) in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):
            quad(bm, tags, [(xa, ya, z0 + 1.0), (xb, yb, z0 + 1.0), (xb, yb, zt), (xa, ya, zt)], WINDOW)
        for x in (x0, x1):
            for y in (y0, y1):
                beam(bm, tags, (x, y, z0 + 1.0), (x, y, zt), 0.14, STEEL)
    else:
        box(bm, tags, (x0, y0, z0 + 1.0), (x1, y1, zt), "glass")
    box(bm, tags, (x0 - 0.4, y0 - 0.4, zt), (x1 + 0.4, y1 + 0.4, zt + 0.3), ROOF)


def roof_top(c):
    """Height of the barrel roof's ridge over a hall of half-width c."""
    return EAVE + 0.2 * (2 * c + 0.32)


# --- station furniture ----------------------------------------------------------------------------------------------


def platform(bm, tags, x0, x1, y0, y1, lod, edge_x=None):
    """A level platform, its walking surface at PLATFORM (1.0 m), with a yellow safety line along the cabin edge."""
    box(bm, tags, (x0, y0, -0.4), (x1, y1, PLATFORM), "concrete", top=PLATFORM_TOP)
    if lod == 0 and edge_x is not None:
        inner = 0.25 if edge_x == x0 else -0.25
        xa, xb = sorted((edge_x + inner, edge_x + inner * 1.6))
        quad(bm, tags, [(xa, y0, PLATFORM + 0.003), (xb, y0, PLATFORM + 0.003), (xb, y1, PLATFORM + 0.003), (xa, y1, PLATFORM + 0.003)], "lift-yellow")


def operator_cabin(bm, tags, x0, x1, y0, y1, z0, lod, window_side=1):
    """Operator cabin on a platform: timber base, a glazed band all round (palette glass), a flat steel roof."""
    if lod > 0:
        box(bm, tags, (x0, y0, z0), (x1, y1, z0 + 2.5), "timber-light")
        return
    box(bm, tags, (x0, y0, z0), (x1, y1, z0 + 1.0), "timber-light")
    box(bm, tags, (x0 + 0.05, y0 + 0.05, z0 + 1.0), (x1 - 0.05, y1 - 0.05, z0 + 2.2), "glass")
    for x in (x0, x1):
        for y in (y0, y1):
            beam(bm, tags, (x, y, z0 + 1.0), (x, y, z0 + 2.2), 0.1, "timber-dark")
    box(bm, tags, (x0 - 0.2, y0 - 0.2, z0 + 2.2), (x1 + 0.2, y1 + 0.2, z0 + 2.45), STEEL)
    # Control desk under the window towards the cabins.
    xd = x0 + 0.05 if window_side < 0 else x1 - 0.55
    box(bm, tags, (xd, y0 + 0.3, z0 + 0.8), (xd + 0.5, y1 - 0.3, z0 + 1.05), "rubber")


def bullwheel(gauge, lod=0):
    """The turning bullwheel: rim with the cable groove at radius gauge/2 and CABLE_HEIGHT, spokes and hub."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    h = CABLE_HEIGHT
    seg = 32 if lod == 0 else 10
    ring(bm, tags, (0, 0), r - 0.18, r + 0.05, h - 0.12, h + 0.12, seg, "galvanised")
    spokes = 8 if lod == 0 else 2
    for i in range(spokes):
        a = math.pi * i / spokes
        p0 = ((r - 0.16) * math.cos(a), (r - 0.16) * math.sin(a), h + 0.1)
        p1 = (-(r - 0.16) * math.cos(a), -(r - 0.16) * math.sin(a), h + 0.1)
        beam(bm, tags, p0, p1, 0.14, RAIL, 0.18)
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.5, h - 0.05, h + 0.55, 12, STEEL)
    return bm, tags


def _shaft(bm, tags, lod):
    cylinder(bm, tags, (0, 0, 0), "z", 0.22, CABLE_HEIGHT + 0.5, EAVE - 0.5, 8 if lod == 0 else 4, STEEL)


def _line_sheaves(bm, tags, x, y, lod):
    """Where the cable leaves the rail line in a mid-station: a sheave battery under the cable on a bracket."""
    beam(bm, tags, (x, y - 1.4, CABLE_HEIGHT - 0.5), (x, y + 1.4, CABLE_HEIGHT - 0.5), 0.16, STEEL, 0.2)
    inboard = -1 if x > 0 else 1
    beam(bm, tags, (x, y, CABLE_HEIGHT - 0.5), (x + inboard * 0.6, y, CABLE_HEIGHT - 0.5), 0.14, STEEL)
    beam(bm, tags, (x + inboard * 0.6, y, CABLE_HEIGHT - 0.5), (x + inboard * 0.6, y, EAVE - 0.5), 0.14, STEEL)
    if lod == 0:
        for i in range(4):
            yy = y - 1.05 + 0.7 * i
            cylinder(bm, tags, (0, yy, CABLE_HEIGHT - 0.22), "x", 0.22, x - 0.07, x + 0.07, 6, "rubber", caps=False, phase=math.pi / 6)


# --- stations -------------------------------------------------------------------------------------------------------


def base_station(spec, lod=0):
    """Drive station: an enclosed hall over the whole cabin rail with an open front where the line leaves, the rail with
    conveyor tyres, a parking rail branching off behind the turnaround, the drive over the bullwheel, a machine room
    beside the hall, the operator cabin over the boarding zone, and level platforms on both sides: the entrance
    (boarding, up side) and the exit (unloading, down side)."""
    bm, tags = bmesh.new(), {}
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    y0, y1 = -(r + 16.5), TERMINAL + 1.0
    edge = r + w / 2 + GAP
    hall(bm, tags, c, y0, y1, False, True, {1: [(3.0, 6.0, "rental-blue")], -1: [(3.0, 6.0, "lime")]}, lod)
    girder = EAVE - 0.5
    rail(bm, tags, terminal_path(r, 1, 2.0 if lod == 0 else 4.0), lod, girder, tyre_limit=TERMINAL - 0.4)
    # Parking rail: off the back of the turnaround, splitting into two sidings under the hall's rear.
    py = -r
    park = [(0.0, py, (1.0, 0.0)), (0.0, py - 2.0, (1.0, 0.0))]
    rail(bm, tags, park, lod, girder, tyre_limit=0.0)
    for side in (-1, 1):
        siding = [(0.0, py - 2.0, (1, 0)), (side * 2.0, py - 5.0, (1, 0)), (side * 2.0, py - 15.0, (1, 0))]
        rail(bm, tags, siding, lod, girder, tyre_limit=0.0, hanger_every=5.0)
    if lod == 0:
        box(bm, tags, (-2.6, py - 15.3, 0.0), (2.6, py - 15.0, 1.2), "lift-yellow")   # buffer stop wall
    # Platforms: entrance side (+X, boarding), exit side (-X, unloading), staff platform between the rails.
    platform(bm, tags, edge, c - 0.12, 0.0, 13.0, lod, edge_x=edge)
    platform(bm, tags, -(c - 0.12), -edge, 0.0, 13.0, lod, edge_x=-edge)
    platform(bm, tags, -(r - 1.6), r - 1.6, 0.5, 12.0, lod)
    operator_cabin(bm, tags, edge + 0.5, c - 0.45, 9.0, 12.2, PLATFORM, lod, window_side=-1)
    # Drive: shaft from the wheel hub, gearbox and motor on a bed under the roof girders.
    _shaft(bm, tags, lod)
    box(bm, tags, (-1.4, -(r + 1.2), 5.75), (1.4, 0.8, 5.95), STEEL)
    box(bm, tags, (-0.8, -0.7, 5.95), (0.8, 0.7, 6.75), "motor-green")
    cylinder(bm, tags, (0, 0, 6.35), "y", 0.45, -0.7, -(r + 1.0), 12 if lod == 0 else 4, "motor-green", caps=lod == 0)
    if lod == 0:
        for i in range(6):
            y = -1.1 - 0.32 * i
            cylinder(bm, tags, (0, 0, 6.35), "y", 0.5, y - 0.06, y, 12, STEEL, caps=False)
    # Machine room beside the hall, behind the wheel: switchgear, the control room and the emergency drive.
    m0, m1 = -(r + 13.0), -(r + 3.0)
    mx0, mx1 = -c - 6.5, -c - 0.16
    box(bm, tags, (mx0, m0, 0.0), (mx1, m1, 4.4), CLADDING)
    ck._gable(bm, tags, mx0, mx1, m0, m1, 4.4, pitch_deg=14.0, over=0.35, along="y")
    if lod == 0:
        box(bm, tags, (mx0 - 0.06, m0 + 1.5, 0.0), (mx0, m0 + 2.7, 2.3), STEEL)
        for y in (m0 + 4.0, m0 + 6.5, m1 - 1.2):
            box(bm, tags, (mx0 - 0.06, y - 0.8, 1.8), (mx0, y + 0.8, 3.2), "glass")
        box(bm, tags, (mx0 + 1.0, m1, 3.4), (mx0 + 2.4, m1 + 0.06, 4.0), "lit-warm")
    return bm, tags


def top_station(spec, lod=0):
    """Return station: the same hall, rail and tyres, a tensioning carriage holding the wheel on rails with its
    hydraulic ram to a concrete anchor at the back wall, the operator cabin, and platforms on both sides: the exit
    (unloading, up side) and the entrance for riders going down (boarding, down side)."""
    bm, tags = bmesh.new(), {}
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    y0, y1 = -(TERMINAL + 1.0), r + 6.5
    edge = r + w / 2 + GAP
    hall(bm, tags, c, y0, y1, True, False, {1: [(-6.0, -3.0, "lime")], -1: [(-6.0, -3.0, "rental-blue")]}, lod)
    rail(bm, tags, terminal_path(r, -1, 2.0 if lod == 0 else 4.0), lod, EAVE - 0.5, tyre_limit=TERMINAL - 0.4)
    platform(bm, tags, edge, c - 0.12, -13.0, 0.0, lod, edge_x=edge)
    platform(bm, tags, -(c - 0.12), -edge, -13.0, 0.0, lod, edge_x=-edge)
    platform(bm, tags, -(r - 1.6), r - 1.6, -12.0, -0.5, lod)
    operator_cabin(bm, tags, -(c - 0.45), -(edge + 0.5), -12.2, -9.0, PLATFORM, lod, window_side=1)
    # Tensioning carriage: two rails under the roof behind the wheel, the carriage over the shaft, the ram to the anchor.
    _shaft(bm, tags, lod)
    for x in (-1.0, 1.0):
        beam(bm, tags, (x, -1.4, 5.85), (x, r + 4.6, 5.85), 0.24, STEEL, 0.28)
    box(bm, tags, (-1.3, -1.0, 6.0), (1.3, 1.0, 6.6), "lift-yellow")
    cylinder(bm, tags, (0, 0, 6.3), "y", 0.16 if lod == 0 else 0.22, 1.0, r + 4.6, 8 if lod == 0 else 4, "galvanised", caps=False)
    box(bm, tags, (-1.0, r + 4.6, 0.0), (1.0, r + 6.0, 6.9), "concrete")
    if lod == 0:
        cylinder(bm, tags, (0, 0, 6.3), "y", 0.28, 1.0, 2.9, 10, "lift-yellow", caps=False)
        for x in (-1.0, 1.0):
            for y in (-0.7, 0.7):
                cylinder(bm, tags, (0, y, 5.98), "x", 0.13, x - 0.07, x + 0.07, 6, "rubber", caps=False)
        # Tension gauge board and a warning band on the anchor.
        box(bm, tags, (-0.7, r + 4.54, 4.0), (0.7, r + 4.6, 4.4), "lift-yellow")
    return bm, tags


def mid_station(spec, lod=0):
    """Mid-station: a long hall open at both ends where both cables leave the line, run straight through on rails with
    conveyor tyres past platforms on both outer sides, and rejoin it; no bullwheel. Sheave batteries mark where the
    cable leaves and rejoins the rail at both ends of both sides; the operator cabin stands between the rails."""
    bm, tags = bmesh.new(), {}
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    edge = r + w / 2 + GAP
    y0, y1 = -(MID_HALF + 1.0), MID_HALF + 1.0
    doors = {s: [(-6.0, -3.0, "rental-blue"), (3.0, 6.0, "lime")] for s in (1, -1)}
    hall(bm, tags, c, y0, y1, True, True, doors, lod)
    for x in (r, -r):
        rail(bm, tags, straight_path(x, -MID_HALF, MID_HALF, 2.0 if lod == 0 else 6.5), lod, EAVE - 0.5, tyre_limit=MID_HALF - 0.4)
        for y in (-(MID_HALF - 1.6), MID_HALF - 1.6):
            _line_sheaves(bm, tags, x, y, lod)
    platform(bm, tags, edge, c - 0.12, -10.0, 10.0, lod, edge_x=edge)
    platform(bm, tags, -(c - 0.12), -edge, -10.0, 10.0, lod, edge_x=-edge)
    inner = r - w / 2 - GAP
    platform(bm, tags, -inner, inner, -10.0, 10.0, lod, edge_x=None)
    if lod == 0:
        for x in (-inner, inner):
            ex = x - 0.25 if x > 0 else x + 0.25
            xa, xb = sorted((x, ex))
            quad(bm, tags, [(xa, -10.0, PLATFORM + 0.003), (xb, -10.0, PLATFORM + 0.003), (xb, 10.0, PLATFORM + 0.003), (xa, 10.0, PLATFORM + 0.003)], "lift-yellow")
    half = min(1.3, inner - 0.3)
    operator_cabin(bm, tags, -half, half, -1.6, 1.6, PLATFORM, lod)
    return bm, tags


def parking_slots(spec):
    """Where spare cabins stand on the base station's parking sidings (grip points, station frame)."""
    r = spec["gauge"] / 2
    return [(side * 2.0, -r - 6.5 - 2.6 * k, CABLE_HEIGHT) for side in (-1, 1) for k in range(4)]


# --- towers ---------------------------------------------------------------------------------------------------------

TOWER_MIN = 8                 # GondolaLiftCatalogue tower heights, ground to cable, 1 m steps
TOWER_MAX = 40
SHEAVES = 8                   # sheaves per train (LOD0)
ARM_Z = 1.3                   # crossarm above the cable point on both variants


def tower_head(gauge, compression, lod=0):
    """A gondola tower head, pivot = cable point, mast socket HEAD_OFFSET below. A crossarm above the cable on both
    variants (so the cabins' hangers pass under it on the outboard side), with an inboard bracket down to an
    eight-sheave train under (support) or over (compression) each cable at x = +-gauge/2, a catwalk with a railing
    along the arm and a maintenance gantry; the post continues the mast. The cable passes the sheaves of both
    variants at the pivot height."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    cylinder(bm, tags, (0, 0, 0), "z", 0.45, -HEAD_OFFSET, ARM_Z + 0.25, 8 if lod == 0 else 4, STEEL, caps=lod == 0, phase=math.pi / 8)
    beam(bm, tags, (-(r + 0.7), 0, ARM_Z), (r + 0.7, 0, ARM_Z), 0.4, "lift-yellow" if lod == 0 else STEEL, 0.5)
    sheave_z = 0.24 if compression else -0.24
    rocker_z = 0.55 if compression else -0.55
    for side in (-1, 1):
        x = side * r
        inboard = x - side * 0.45
        beam(bm, tags, (inboard, 0, ARM_Z), (inboard, 0, rocker_z), 0.2, STEEL)
        beam(bm, tags, (inboard, 0, rocker_z), (x, 0, rocker_z), 0.16, STEEL)
        if lod > 0:
            box(bm, tags, (x - 0.08, -1.8, sheave_z - 0.24), (x + 0.08, 1.8, sheave_z + 0.24), "rubber")
            continue
        beam(bm, tags, (x, -2.0, rocker_z), (x, 2.0, rocker_z), 0.14, STEEL, 0.24)
        for i in range(SHEAVES):
            y = -1.75 + 0.5 * i
            cylinder(bm, tags, (0, y, sheave_z), "x", 0.22, x - 0.07, x + 0.07, 6, "rubber", caps=False, phase=math.pi / 6)
    if lod == 0:
        # Catwalk on the -Y side of the arm, its railing, and the maintenance gantry over the post.
        box(bm, tags, (-(r + 0.6), -0.95, ARM_Z - 0.3), (r + 0.6, -0.3, ARM_Z - 0.25), "galvanised")
        beam(bm, tags, (-(r + 0.6), -0.95, ARM_Z + 0.75), (r + 0.6, -0.95, ARM_Z + 0.75), 0.05, "galvanised")
        for x in (-(r + 0.6), 0.0, r + 0.6):
            beam(bm, tags, (x, -0.95, ARM_Z - 0.25), (x, -0.95, ARM_Z + 0.75), 0.05, "galvanised")
        beam(bm, tags, (0, 0, ARM_Z + 0.25), (0, 0, ARM_Z + 1.6), 0.14, STEEL)
        beam(bm, tags, (-1.2, 0, ARM_Z + 1.6), (1.2, 0, ARM_Z + 1.6), 0.12, STEEL)
    return bm, tags


# --- cabins ---------------------------------------------------------------------------------------------------------

CABIN_DEPTH = 2.0             # along the line
CHAMFER = 0.25                # the cabin's corners
INSIDE_HEIGHT = 2.3           # floor to ceiling at the door (spec 2.2-2.5)
SILL = 1.0                    # body (BODY) up to the window sill, above the floor
DOOR_HALF = 0.5               # the door opening runs from y = -0.5 to +0.5: 1.0 m clear
SEAT_HEIGHT = 0.45
BENCH_DEPTH = 0.42


def _octagon(half_w, half_d, c):
    return [(half_w - c, -half_d), (half_w, -half_d + c), (half_w, half_d - c), (half_w - c, half_d),
            (-half_w + c, half_d), (-half_w, half_d - c), (-half_w, -half_d + c), (-half_w + c, -half_d)]


def _band(bm, tags, ring_pts, z0, z1, look, skip=None):
    """The outside of a prism band between z0 and z1 round a closed ring (counter-clockwise from above); side i runs
    from ring_pts[i] to ring_pts[i + 1]. `skip(i)` leaves a side open (the door)."""
    n = len(ring_pts)
    for i in range(n):
        if skip is not None and skip(i):
            continue
        (xa, ya), (xb, yb) = ring_pts[i], ring_pts[(i + 1) % n]
        quad(bm, tags, [(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], look)


def sitting_points(spec):
    """Middle of each place on the two benches, in the cabin frame (grip at the origin): the back bench (facing +Y)
    first, then the front bench (facing -Y), seats/2 on each across the cabin's width."""
    per = spec["seats"] // 2
    w = spec["width"] - 0.2
    z = -GRIP_TO_FLOOR + SEAT_HEIGHT + 0.02
    yb = -CABIN_DEPTH / 2 + 0.08 + BENCH_DEPTH / 2
    pts = []
    for y in (yb, -yb):
        for i in range(per):
            pts.append((-w / 2 + w / per * (i + 0.5), y, z))
    return pts


def cabin(spec, doors_open, lod=0):
    """A gondola cabin: detachable grip with running wheels, a hanger to the roof, an octagonal cabin with the body
    (BODY, the colour slot) up to the window sill, windows all round (WINDOW), a band and a roof (ROOF) over them, two
    benches facing each other across the cabin with a backrest each, a ski holder on the back, and two sliding doors
    in the middle of the +X side: closed in the opening, or open, slid aside along the outside of the wall."""
    bm, tags = bmesh.new(), {}
    hw, hd = spec["width"] / 2, CABIN_DEPTH / 2
    f = -GRIP_TO_FLOOR
    sill, top = f + SILL, f + INSIDE_HEIGHT
    roof = top + 0.18
    ring_pts = _octagon(hw, hd, CHAMFER)
    door_side = 1  # ring side from (hw, -hd + c) to (hw, hd - c)
    if lod > 0:
        beam(bm, tags, (0, 0, 0.1), (0, 0, roof), 0.12, STEEL)
        box(bm, tags, (-hw, -hd, f - 0.12), (hw, hd, sill), BODY)
        box(bm, tags, (-hw + 0.01, -hd + 0.01, sill), (hw - 0.01, hd - 0.01, top), WINDOW)
        box(bm, tags, (-hw - 0.03, -hd - 0.03, top), (hw + 0.03, hd + 0.03, roof), ROOF)
        if doors_open:
            for s in (-1, 1):
                box(bm, tags, (hw + 0.02, s * DOOR_HALF, f + 0.05), (hw + 0.07, s * (2 * DOOR_HALF), top - 0.05), BODY)
        return bm, tags

    # Grip on the cable, with two running wheels on top for the station rail, and the hanger down to the roof.
    box(bm, tags, (-0.12, -0.34, -0.38), (0.12, 0.34, 0.1), "galvanised")
    for y in (-0.24, 0.24):
        cylinder(bm, tags, (0, y, 0.32), "x", 0.13, -0.06, 0.06, 6, TYRE, caps=False)
    box(bm, tags, (-0.08, -0.32, 0.1), (0.08, 0.32, 0.2), STEEL)
    beam(bm, tags, (0, 0, -0.38), (0, 0, roof + 0.25), 0.12, STEEL)
    beam(bm, tags, (-0.5, 0, roof + 0.25), (0.5, 0, roof + 0.25), 0.1, STEEL)
    for x in (-0.5, 0.5):
        beam(bm, tags, (x, 0, roof + 0.25), (x * 1.3, 0, roof), 0.08, STEEL)

    # Floor, body, windows, the band under the roof and the roof (a low hip over the octagon).
    ngon(bm, tags, [(x, y, f - 0.12) for x, y in ring_pts], BODY, up=False)
    _band(bm, tags, ring_pts, f - 0.12, sill, BODY, skip=lambda i: i == door_side)
    _band(bm, tags, ring_pts, sill, top - 0.12, WINDOW, skip=lambda i: i == door_side)
    _band(bm, tags, ring_pts, top - 0.12, top, BODY)
    # The door side: frame posts and the header between the two leaves' slots.
    for s in (-1, 1):
        y0, y1 = s * DOOR_HALF, s * (hd - CHAMFER)
        quad(bm, tags, [(hw, min(y0, y1), f - 0.12), (hw, max(y0, y1), f - 0.12), (hw, max(y0, y1), sill), (hw, min(y0, y1), sill)], BODY)
        quad(bm, tags, [(hw, min(y0, y1), sill), (hw, max(y0, y1), sill), (hw, max(y0, y1), top - 0.12), (hw, min(y0, y1), top - 0.12)], WINDOW)
    ring_roof = _octagon(hw + 0.04, hd + 0.04, CHAMFER)
    _band(bm, tags, ring_roof, top, roof, ROOF)
    ngon(bm, tags, [(x * 0.7, y * 0.75, roof + 0.12) for x, y in ring_roof], ROOF)
    for i in range(len(ring_roof)):
        (xa, ya), (xb, yb) = ring_roof[i], ring_roof[(i + 1) % len(ring_roof)]
        quad(bm, tags, [(xa, ya, roof), (xb, yb, roof), (xb * 0.7, yb * 0.75, roof + 0.12), (xa * 0.7, ya * 0.75, roof + 0.12)], ROOF)

    # Benches across the cabin at both ends, facing each other, with backrests against the end walls.
    for s in (-1, 1):
        y_wall = s * (hd - 0.08)
        y_edge = s * (hd - 0.08 - BENCH_DEPTH)
        box(bm, tags, (-hw + 0.12, min(y_wall, y_edge), f), (hw - 0.12, max(y_wall, y_edge), f + SEAT_HEIGHT), "seat-padding")
        box(bm, tags, (-hw + 0.12, min(y_wall, y_wall - s * 0.1), f + SEAT_HEIGHT), (hw - 0.12, max(y_wall, y_wall - s * 0.1), f + SEAT_HEIGHT + 0.5), "seat-padding")

    # Ski holder on the back (-Y) end: a frame with slots, outside the body.
    yb = -hd - 0.12
    beam(bm, tags, (-hw * 0.7, yb, f + 0.35), (hw * 0.7, yb, f + 0.35), 0.06, "galvanised", 0.12)
    beam(bm, tags, (-hw * 0.7, yb, f + 1.3), (hw * 0.7, yb, f + 1.3), 0.06, "galvanised", 0.12)
    for x in (-hw * 0.7, hw * 0.7):
        beam(bm, tags, (x, -hd, f + 0.35), (x, yb, f + 0.35), 0.05, "galvanised")
        beam(bm, tags, (x, -hd, f + 1.3), (x, yb, f + 1.3), 0.05, "galvanised")

    # Sliding doors: two leaves, body below the sill, glass above, each DOOR_HALF wide.
    for s in (-1, 1):
        if doors_open:
            x, ya, yb2 = hw + 0.06, s * DOOR_HALF, s * (2 * DOOR_HALF)
        else:
            x, ya, yb2 = hw + 0.01, 0.0, s * DOOR_HALF
        y0, y1 = sorted((ya, yb2))
        box(bm, tags, (x - 0.025, y0, f - 0.05), (x + 0.025, y1, sill), BODY)
        quad(bm, tags, [(x + 0.026, y0, sill), (x + 0.026, y1, sill), (x + 0.026, y1, top - 0.14), (x + 0.026, y0, top - 0.14)], WINDOW)
        beam(bm, tags, (x, y0, top - 0.14), (x, y1, top - 0.14), 0.05, STEEL)
    # The door rail over the opening, along which the leaves slide.
    beam(bm, tags, (hw + 0.06, -2 * DOOR_HALF, top - 0.06), (hw + 0.06, 2 * DOOR_HALF, top - 0.06), 0.05, STEEL)
    return bm, tags


CABIN_PARTS = ("Cabin_DoorsClosed", "Cabin_DoorsOpen")
