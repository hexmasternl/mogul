"""Detachable chairlift kit (assets-detachable-chair-lift-models design §6): terminals, bullwheels, tower pieces and
chairs in every bar and cover pose for the Detachable Quad, Six and Eight.

Run inside Blender with art/blender, art/blender/lifts/tow, art/blender/lifts/chair and art/blender/lifts/detachable
on sys.path. Every part function returns (bmesh, tags): each face's look is a palette swatch name, ROOF for the
snow-collecting roof slot or COVER for the tinted cover glass slot (MogulCoverGlass, the one extra material).

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Terminals: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  CABLE_HEIGHT (3.4 m) and a diameter equal to the gauge. The chair rail runs level along the cable line from the
  attach/detach point TERMINAL (16 m) out to the wheel tangent and round the turnaround at gauge/2, so a chair's grip
  follows the cable line exactly and its seat (2.9 m under the grip) passes 0.5 m above the loading zone (z = 0).
  Base: the line leaves towards +Y, load line at y = +2 on the up side. Top: the line arrives from -Y, the unloading
  point at y = -2 on the up side.
- Towers: the shared Tower_Foundation of the fixed-grip kit, Tower_MastSegment_L (1 m, wider tube, stacked, never
  scaled) and Tower_Head_{Type}_{Support|Compression} whose pivot is the cable point, mast socket 2 m below.
- Chairs: pivot at the grip on the cable, hanging along -Z, facing +Y. Seat surface at z = -2.9. Sitting points
  are child empties SitPoint_1..n in the middle of each place.
"""
import math

import bmesh

import chair_kit as ck
import tow_kit as tk
from tow_kit import ROOF, beam, box, cylinder, hexa, ring

CABLE_HEIGHT = 3.4
GRIP_TO_SEAT = 2.9
HEAD_OFFSET = 2
SLOW = 4.0
TERMINAL = 16.0
LOAD_LINE = 2.0
UNLOAD_BEFORE = 2.0
RAIL_Z = CABLE_HEIGHT + 0.45       # the guide rail the grip's running wheels sit on
TYRE_PITCH = 1.2

COVER = "COVER"
COVER_MATERIAL = "MogulCoverGlass"

STEEL = "detachable-steel"
PADDING = "seat-padding"
TYRE = "tyre"
CLADDING = "cladding"

TYPES = {
    # name: gauge, seats, seat width (spec: 2.2-2.5 / 3.2-3.6 / 4.3-4.8 m)
    "Quad": {"gauge": 5.6, "seats": 4, "width": 2.35},
    "Six": {"gauge": 6.2, "seats": 6, "width": 3.45},
    "Eight": {"gauge": 6.8, "seats": 8, "width": 4.6},
}


# --- terminals ----------------------------------------------------------------------------------------------------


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
        beam(bm, tags, p0, p1, 0.14, STEEL, 0.18)
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.45, h - 0.05, h + 0.5, 12, "steel")
    return bm, tags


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


def _rail(bm, tags, gauge, direction, lod):
    """The guide rail as a box beam along the U, with hangers up to the frame and conveyor tyres every 1.2 m."""
    pts = rail_path(gauge, direction, 2.0 if lod == 0 else 4.0)
    w = 0.16
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        beam(bm, tags, (x0, y0, RAIL_Z), (x1, y1, RAIL_Z), w, STEEL, 0.22)
    if lod > 0:
        return
    # Conveyor tyres just under the rail, outside the grip line, every 1.2 m along the rail.
    tyres = rail_path(gauge, direction, TYRE_PITCH)
    r = gauge / 2
    for i, (x, y) in enumerate(tyres):
        if abs(y) > TERMINAL - 0.3:
            continue
        # Axis across the rail: radial in the turnaround, along X on the straights.
        on_turn = (direction > 0 and y < 0) or (direction < 0 and y > 0)
        out = 0.32
        if on_turn:
            d = math.hypot(x, y) or 1.0
            cx, cy = x + x / d * out, y + y / d * out
            axis = "x" if abs(x) > abs(y) else "y"
        else:
            cx, cy = x + (out if x > 0 else -out), y
            axis = "x"
        cylinder(bm, tags, (0, cy, RAIL_Z - 0.18) if axis == "x" else (cx, 0, RAIL_Z - 0.18), axis, 0.2,
                 (cx - 0.09) if axis == "x" else (cy - 0.09), (cx + 0.09) if axis == "x" else (cy + 0.09), 6, TYRE, caps=False)
    # Hangers from the rail up to the frame every 4 m on the straights.
    for side in (-1, 1):
        for k in range(5):
            y = direction * (k * 4.0)
            beam(bm, tags, (side * r, y, RAIL_Z + 0.11), (side * r, y, 5.0), 0.1, STEEL)


def _frame_and_roof(bm, tags, gauge, direction, lod):
    """Posts, eave beams, cladding fascia and a low-pitched roof over the whole rail; the long, enclosed look."""
    r = gauge / 2
    c = r + 1.6
    back = -direction * (r + 1.8)
    front = direction * (TERMINAL + 0.8)
    y0, y1 = min(back, front), max(back, front)
    eave = 5.6
    posts = 5 if lod == 0 else 2
    for side in (-1, 1):
        for i in range(posts):
            y = y0 + (y1 - y0) * i / (posts - 1)
            beam(bm, tags, (side * c, y, 0.0), (side * c, y, eave - 0.6), 0.28 if lod == 0 else 0.4, STEEL)
    # Cladding fascia all round under the eave (the closed, boxy terminal look), with a dark band at its foot.
    box(bm, tags, (-c - 0.1, y0, eave - 1.3), (c + 0.1, y1, eave), CLADDING)
    if lod == 0:
        box(bm, tags, (-c - 0.14, y0, eave - 1.36), (c + 0.14, y1, eave - 1.26), STEEL)
        # Cross girders carrying the rail hangers and the wheel shaft.
        for i in range(6):
            y = y0 + 0.5 + (y1 - y0 - 1.0) * i / 5
            beam(bm, tags, (-c, y, 5.0), (c, y, 5.0), 0.2, STEEL, 0.3)
        cylinder(bm, tags, (0, 0, 0), "z", 0.2, CABLE_HEIGHT + 0.5, 5.0, 8, "steel")
    ck._gable(bm, tags, -c, c, y0, y1, eave, pitch_deg=12.0, over=0.4, along="y", t=0.2)
    return y0, y1


def _platform(bm, tags, x0, x1, y0, y1):
    box(bm, tags, (x0, y0, -0.6), (x1, y1, 0.0), "concrete")


def _cabin(bm, tags, x0, x1, y0, y1, window_x, lod):
    """Operator cabin: timber cladding, pitched roof, a wide window onto the loading or unloading zone."""
    ck._hut(bm, tags, x0, x1, y0, y1, window_x, lod)


def _fences(bm, tags, x, y0, y1):
    for y in (y0, (y0 + y1) / 2, y1):
        beam(bm, tags, (x, y, 0.0), (x, y, 1.0), 0.08, "galvanised")
    beam(bm, tags, (x, y0, 1.0), (x, y1, 1.0), 0.07, "galvanised")


def base_terminal(gauge, lod=0):
    """Drive terminal: platform, frame and roof over the rail, rail with conveyor tyres, the motor and gearbox on the
    frame behind the wheel, a machine room behind, an operator cabin overlooking the loading zone on the up side, and
    the loading zone with its load line 2 m past the tangent and side fences."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    _platform(bm, tags, -(r + 2.4), r + 5.6, -(r + 11.5), TERMINAL + 1.5)
    y0, _ = _frame_and_roof(bm, tags, gauge, 1, lod)
    _rail(bm, tags, gauge, 1, lod)
    # Drive: gearbox over the wheel shaft and the motor behind it, on a bed under the roof.
    box(bm, tags, (-1.2, -(r + 1.4), 5.1), (1.2, 0.6, 5.3), STEEL)
    box(bm, tags, (-0.7, -0.6, 5.3), (0.7, 0.6, 6.0), "motor-green")
    cylinder(bm, tags, (0, 0, 5.75), "y", 0.42, -0.6, -(r + 1.2), 12 if lod == 0 else 4, "motor-green", caps=lod == 0)
    if lod == 0:
        for i in range(6):
            y = -1.0 - 0.3 * i
            cylinder(bm, tags, (0, 0, 5.75), "y", 0.47, y - 0.06, y, 12, "steel", caps=False)
    # Machine room behind the terminal.
    m0, m1 = -(r + 11.0), -(r + 2.6)
    box(bm, tags, (-3.0, m0, 0.0), (3.0, m1, 3.6), CLADDING)
    ck._gable(bm, tags, -3.0, 3.0, m0, m1, 3.6, pitch_deg=20.0, over=0.35, along="y")
    if lod == 0:
        for y in (m0 + 1.5, (m0 + m1) / 2, m1 - 1.5):
            box(bm, tags, (3.0, y - 0.7, 1.6), (3.06, y + 0.7, 2.6), "glass")
        box(bm, tags, (-0.8, m1, 0.0), (0.8, m1 + 0.06, 2.6), STEEL)
    # Loading zone under the up rail: mat, load line at y = +2, fences either side of the up-side lane.
    box(bm, tags, (r - 1.6, -0.8, 0.0), (r + 1.6, 7.0, 0.01), "rubber")
    if lod == 0:
        box(bm, tags, (r - 1.6, LOAD_LINE - 0.07, 0.01), (r + 1.6, LOAD_LINE + 0.07, 0.02), "lift-yellow")
        _fences(bm, tags, r + 1.8, -0.8, 7.0)
        _fences(bm, tags, r - 1.8, 3.0, 7.0)
    _cabin(bm, tags, r + 2.3, r + 5.3, -0.4, 3.4, -1, lod)
    return bm, tags


def top_terminal(gauge, lod=0):
    """Return terminal: the same frame, roof, rail and conveyor, a tensioning carriage holding the wheel on rails with
    its hydraulic ram, an operator cabin on the down side and the unloading ramp on the up side, its top edge 2 m
    before the tangent, sloping away from the line."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    _platform(bm, tags, -(r + 5.6), r + 2.4, -(TERMINAL + 1.5), r + 9.0)
    _frame_and_roof(bm, tags, gauge, -1, lod)
    _rail(bm, tags, gauge, -1, lod)
    # Tensioning carriage: two rails behind the wheel under the roof, the carriage over the shaft, the ram to an anchor.
    for x in (-0.9, 0.9):
        beam(bm, tags, (x, -1.2, 5.05), (x, r + 4.2, 5.05), 0.22, STEEL, 0.26)
    box(bm, tags, (-1.2, -0.9, 5.2), (1.2, 0.9, 5.7), "lift-yellow")
    cylinder(bm, tags, (0, 0, 5.45), "y", 0.16 if lod == 0 else 0.22, 0.9, r + 3.0, 8 if lod == 0 else 4, "galvanised", caps=False)
    box(bm, tags, (-0.8, r + 3.0, 5.15), (0.8, r + 4.4, 5.9), "concrete")
    if lod == 0:
        cylinder(bm, tags, (0, 0, 5.45), "y", 0.26, 0.9, 2.6, 10, "lift-yellow", caps=False)
        for x in (-0.9, 0.9):
            for y in (-0.6, 0.6):
                cylinder(bm, tags, (0, y, 5.12), "x", 0.12, x - 0.06, x + 0.06, 6, "rubber", caps=False)
    # Unloading ramp: a deck under the up rail up to its top edge, then sloping down away from the line (+X).
    edge = -UNLOAD_BEFORE
    box(bm, tags, (r - 1.6, edge - 4.0, -0.6), (r + 1.6, edge, 0.0), "snow-shade")
    ck._wedge(bm, tags, r + 1.6, r + 7.5, edge - 4.0, edge + 0.8, -1.8, 0.0, -1.3, "snow-shade")
    if lod == 0:
        box(bm, tags, (r - 1.6, edge - 0.07, 0.0), (r + 1.6, edge + 0.07, 0.02), "lift-yellow")
        _fences(bm, tags, r - 1.8, edge - 6.0, edge - 4.0)
    _cabin(bm, tags, -(r + 5.3), -(r + 2.3), -4.0, -0.2, 1, lod)
    return bm, tags


# --- towers ------------------------------------------------------------------------------------------------------


def tower_mast_segment_l(lod=0):
    """A 1 m piece of the wider mast tube (0.4 m) with the ladder on its -Y side; stacked, never scaled."""
    bm, tags = bmesh.new(), {}
    cylinder(bm, tags, (0, 0, 0), "z", 0.4, 0.0, 1.0, 8 if lod == 0 else 4, STEEL, caps=False, phase=math.pi / 8)
    if lod == 0:
        y = -0.62
        for x in (-0.2, 0.2):
            ck._quad(bm, tags, [(x - 0.025, y, 0.0), (x + 0.025, y, 0.0), (x + 0.025, y, 1.0), (x - 0.025, y, 1.0)], "galvanised", two_sided=True)
        for i in range(3):
            z = 0.17 + i / 3.0
            ck._quad(bm, tags, [(-0.2, y, z - 0.02), (0.2, y, z - 0.02), (0.2, y, z + 0.02), (-0.2, y, z + 0.02)], "galvanised")
    return bm, tags


def tower_head(gauge, compression, lod=0):
    """Crossarm with a six-sheave train under (support) or over (compression) each cable at x = +-gauge/2, a catwalk,
    and the post down to the mast socket at z = -HEAD_OFFSET. Pivot = cable point."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    arm = -1.2 if not compression else 1.2
    cylinder(bm, tags, (0, 0, 0), "z", 0.38, -HEAD_OFFSET, arm + 0.2, 8 if lod == 0 else 4, STEEL, caps=lod == 0, phase=math.pi / 8)
    beam(bm, tags, (-(r + 0.6), 0, arm), (r + 0.6, 0, arm), 0.36, STEEL, 0.44)
    sheave_z = -0.22 if not compression else 0.22
    rocker_z = -0.5 if not compression else 0.5
    sheaves = 6 if lod == 0 else 0
    for side in (-1, 1):
        x = side * r
        beam(bm, tags, (x, 0, arm), (x, 0, rocker_z), 0.2, STEEL)
        if lod == 0:
            beam(bm, tags, (x, -1.6, rocker_z), (x, 1.6, rocker_z), 0.16, STEEL, 0.22)
        for i in range(sheaves):
            y = -1.35 + 0.54 * i
            cylinder(bm, tags, (0, y, sheave_z), "x", 0.22, x - 0.07, x + 0.07, 6, "rubber", caps=False, phase=math.pi / 6)
        if lod > 0:
            box(bm, tags, (x - 0.08, -1.4, sheave_z - 0.22), (x + 0.08, 1.4, sheave_z + 0.22), "rubber")
    if lod == 0:
        cz = -1.4 if not compression else -1.0
        box(bm, tags, (-(r + 0.5), -0.8, cz - 0.05), (r + 0.5, -0.3, cz), "galvanised")
        if compression:
            beam(bm, tags, (0, -0.3, cz), (0, -0.3, arm), 0.1, STEEL)
    return bm, tags


# --- chairs ------------------------------------------------------------------------------------------------------


def sitting_points(width, seats):
    """Middle of each place on the seat surface, in the chair frame (grip at the origin, facing +Y)."""
    return [(-width / 2 + width / seats * (i + 0.5), 0.02, -GRIP_TO_SEAT) for i in range(seats)]


HOOD_PIVOT = (-0.42, 0.62)       # (y, z above the seat): the backrest top, where the hood hinges
HOOD_RADIUS = 1.42
HOOD_SPAN = 118.0                # degrees of arc the hood covers
HOOD_OPEN_FROM = 72.0            # open: from 72° (just over the riders' heads) back to 190°
HOOD_CLOSED_FROM = -46.0         # closed: from the footrest (-46°) up to 72°


def _hood(bm, tags, width, closed, lod):
    """The weather cover: a tinted shell across the whole chair (0.05 m wider each side), hinged at the backrest top.
    Closed it comes down in front of the riders to the footrest and encloses the seat, with side panels; open it
    lies raised above and behind the backrest. One COVER submesh plus a steel edge."""
    s = -GRIP_TO_SEAT
    py, pz = HOOD_PIVOT[0], s + HOOD_PIVOT[1]
    half = width / 2 + 0.08
    start = HOOD_CLOSED_FROM if closed else HOOD_OPEN_FROM
    n = 6 if lod == 0 else 2
    arc = []
    for i in range(n + 1):
        a = math.radians(start + HOOD_SPAN * i / n)
        arc.append((py + HOOD_RADIUS * math.cos(a), pz + HOOD_RADIUS * math.sin(a)))
    for (y0, z0), (y1, z1) in zip(arc, arc[1:]):
        f = bm.faces.new([bm.verts.new((-half, y0, z0)), bm.verts.new((half, y0, z0)),
                          bm.verts.new((half, y1, z1)), bm.verts.new((-half, y1, z1))])
        tags[f] = COVER
    if lod == 0:
        # Side panels: a fan from the hinge to the arc at both ends.
        for x in (-half, half):
            centre = bm.verts.new((x, py, pz))
            for (y0, z0), (y1, z1) in zip(arc, arc[1:]):
                f = bm.faces.new([centre, bm.verts.new((x, y0, z0)), bm.verts.new((x, y1, z1))])
                tags[f] = COVER
        # Steel edge along the free end of the hood.
        y, z = arc[0] if closed else arc[-1]
        beam(bm, tags, (-half, y, z), (half, y, z), 0.05, STEEL)


def chair(width, seats, bar_down, cover=None, lod=0):
    """A detachable chair: grip with running wheels for the rail, hanger, padded seat and backrest per place,
    armrests, the restraint bar with footrest up or down, and optionally the cover open or closed
    (cover = None, "open" or "closed")."""
    bm, tags = bmesh.new(), {}
    s = -GRIP_TO_SEAT
    half = width / 2
    if lod > 0:
        beam(bm, tags, (0, 0, 0.05), (0, -0.45, s + 0.7), 0.12, STEEL)
        box(bm, tags, (-half, -0.3, s - 0.1), (half, 0.3, s), PADDING)
        box(bm, tags, (-half, -0.5, s), (half, -0.36, s + 0.68), PADDING)
        bar = (0.45, s + 0.4) if bar_down else (-0.3, s + 1.42)
        beam(bm, tags, (-half, bar[0], bar[1]), (half, bar[0], bar[1]), 0.08, STEEL)
        if cover:
            _hood(bm, tags, width, cover == "closed", lod)
        return bm, tags
    # Detachable grip: the clamp on the cable, a body with two running wheels on top for the station rail.
    box(bm, tags, (-0.12, -0.32, -0.36), (0.12, 0.32, 0.1), "galvanised")
    for y in (-0.22, 0.22):
        cylinder(bm, tags, (0, y, 0.32), "x", 0.13, -0.06, 0.06, 6, TYRE, caps=False)
    box(bm, tags, (-0.08, -0.3, 0.1), (0.08, 0.3, 0.2), STEEL)
    beam(bm, tags, (0, 0, -0.36), (0, -0.06, s + 1.05), 0.1, STEEL)              # hanger
    beam(bm, tags, (0, -0.06, s + 1.05), (0, -0.48, s + 0.62), 0.1, STEEL)
    beam(bm, tags, (-half, -0.48, s + 0.62), (half, -0.48, s + 0.62), 0.09, STEEL)  # frame behind the backrest
    beam(bm, tags, (-half, -0.3, s - 0.12), (half, -0.3, s - 0.12), 0.08, STEEL)    # frame under the seat
    gap = 0.04
    place = width / seats
    for i in range(seats):
        x0 = -half + place * i + gap / 2
        x1 = x0 + place - gap
        box(bm, tags, (x0, -0.3, s - 0.1), (x1, 0.3, s), PADDING)
        hexa(bm, tags, [(x0, -0.34, s), (x1, -0.34, s), (x1, -0.41, s), (x0, -0.41, s),
                        (x0, -0.42, s + 0.68), (x1, -0.42, s + 0.68), (x1, -0.49, s + 0.68), (x0, -0.49, s + 0.68)], PADDING)
    for x in (-half - 0.05, half + 0.05):
        beam(bm, tags, (x, -0.48, s + 0.6), (x, 0.28, s + 0.28), 0.07, STEEL)
    pivot_z = s + 0.62
    if bar_down:
        bar = (0.45, s + 0.4)
        foot = (0.6, s - 0.45)
    else:
        bar = (-0.3, s + 1.42)
        foot = (-0.05, s + 1.72)
    for x in (-half - 0.05, half + 0.05):
        beam(bm, tags, (x, -0.48, pivot_z), (x, bar[0], bar[1]), 0.06, STEEL)
    beam(bm, tags, (-half - 0.05, bar[0], bar[1]), (half + 0.05, bar[0], bar[1]), 0.06, STEEL)
    beam(bm, tags, (0, bar[0], bar[1]), (0, foot[0], foot[1]), 0.06, STEEL)
    beam(bm, tags, (-half * 0.85, foot[0], foot[1]), (half * 0.85, foot[0], foot[1]), 0.07, STEEL)
    if cover:
        _hood(bm, tags, width, cover == "closed", lod)
    return bm, tags


POSES = {
    # part name: (bar down, cover)
    "Chair_BarUp": (False, None),
    "Chair_BarDown": (True, None),
    "Chair_BarUp_CoverOpen": (False, "open"),
    "Chair_BarDown_CoverOpen": (True, "open"),
    "Chair_BarDown_CoverClosed": (True, "closed"),
    "Chair_BarUp_CoverClosed": (False, "closed"),
}
