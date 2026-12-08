"""Aerial cable car kit (game-play-cable-car design §3, §9, task 5.1): base and top stations, the haul rope bullwheel,
lattice tower pieces and a cabin per size with its carriage, hanger, doors and standing points.

Run inside Blender with art/blender, art/blender/lifts/tow and art/blender/lifts/chair on sys.path. Every part
function returns (bmesh, tags, points): each face's look is a palette swatch name, ROOF for the snow-collecting roof
slot (MogulRoofSlate) or COVER for the shared tinted glass (MogulCoverGlass); `points` are named marker positions the
build script turns into child empties (saddles, stop points, standing points, ...).

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), X across the line, Z up.
- Tracks: two tracks TRACK_SPACING (12 m) apart, centred on x = +-6. Each track has two track ropes ROPE_HALF (0.5 m)
  either side of its centre and the haul rope HAUL_ABOVE (1.2 m) above the track ropes on the track centre.
- Cabin path: the cabin floor. The carriage runs on the track ropes HANGER (6 m) above the floor (design §3).
- Stations (matching CableCarLine / CableCarLayout): the pivot is the line point, the platform end where a cabin stops
  (the line's distance 0 at the base, its full length at the top), on the line centre at station ground; a cabin
  stops with its floor centre at (+-6, 0, PLATFORM_Z = 1 m) and the line's station support, the track rope saddle
  point, is right above it at (+-6 +-0.5, 0, PLATFORM_Z + HANGER = 7 m). The base stands on the ground, the line
  leaves towards +Y; its footprint is 30 m along (y -22..+8) by 18 m across (x +-9). The top's pivot is the bottom of
  its concrete deck (the top of the plinth Unity generates from the terrain), the line arrives from -Y; its footprint
  and deck are 24 m along (y -6..+18) by 16 m across (x +-8). Everything of a station lies inside its footprint; the
  queue entrance point is 10 m behind the base footprint, the exit point 8 m beyond the top's (LiftEnds).
- Bullwheel: horizontal, 4 m across (CableCarLayout.BullwheelDiameter), pivot = wheel centre at haul rope height;
  deflection sheaves bring the haul rope in from the track centres. Drive wheel in the base, return wheel in the top.
- Towers: Tower_Foot (four concrete feet at the legs) and Tower_Section (5 m lattice, stacked, never scaled) stand on
  the ground at the tower axis; Tower_Head's pivot is the saddle line (track rope height) on the tower axis, its
  lattice starts HEAD_DROP (5 m) below. A tower of height h (ground to saddle, 15-60 m) has (h - 5) / 5 sections.
- Cabins: pivot at the floor centre, long axis along Y, doors on both long sides (+-X). Carriage wheels sit on the
  track ropes at z = HANGER (+-ROPE_HALF in x); the haul rope clamps at HANGER + HAUL_ABOVE. Doors are separate
  parts (Doors_Closed / Doors_Open) in the cabin frame. Standing points Stand_001..n on the floor (z = 0).
"""
import math

import bmesh
from mathutils import Vector

import chair_kit as ck
from tow_kit import ROOF, beam, box, cylinder, hexa, ring

COVER = "COVER"
COVER_MATERIAL = "MogulCoverGlass"

TRACK = 6.0                 # track centre at x = +-TRACK
TRACK_SPACING = 2 * TRACK   # 12 m (cable-car-models spec)
ROPE_HALF = 0.5             # track ropes at track +- 0.5 m
HAUL_ABOVE = 1.2            # haul rope above the track ropes, on the track centre
HANGER = 6.0                # cabin floor to track ropes (design §3)
PLATFORM_Z = 1.0            # cabin floor / platform height above the station floor (CableCarLayout.PlatformHeight)
SADDLE_Z = PLATFORM_Z + HANGER
HAUL_Z = SADDLE_Z + HAUL_ABOVE
SECTION = 5.0               # lattice tower section height
HEAD_DROP = 5.0             # head lattice reaches this far below the saddle line
TOWER_HALF = 2.0            # lattice legs at +-2 m
TOWER_HEIGHTS = tuple(range(15, 61, 5))
WHEEL_R = 2.0               # bullwheel groove radius (CableCarLayout.BullwheelDiameter 4 m)

CHAMFER = 0.4
WALL_LOW = 0.95             # cabin wall: painted panel to here, glass to GLASS_TOP
GLASS_TOP = 2.3
CEILING = 2.45              # inside height (spec 2.3-2.6)
ROOF_TOP = 2.75
FLOOR_T = 0.35
DOOR_W = 1.8                # door opening, two 0.9 m leaves that slide apart

STEEL = "detachable-steel"
CABIN = "signal-red"
FRAME = "rubber"
ROPE = "rubber"

TYPES = {
    # cabin size: outside length x width (m) with 0.4 m chamfered corners, doors per long side, carriage length,
    # wheels per track rope. Floor = L x W - 2 x 0.4^2 (spec 26-28 / 32-35 / 48-52 m²).
    "80": {"id": "lift.cablecar.80", "people": 80, "length": 7.2, "width": 3.8, "doors": 1, "carriage": 3.0, "wheels": 4},
    "100": {"id": "lift.cablecar.100", "people": 100, "length": 8.4, "width": 4.0, "doors": 1, "carriage": 3.4, "wheels": 4},
    "150": {"id": "lift.cablecar.150", "people": 150, "length": 12.2, "width": 4.0, "doors": 2, "carriage": 4.4, "wheels": 6},
}


# --- primitives ---------------------------------------------------------------------------------------------------


def face(bm, tags, pts, swatch, want=None):
    """One polygon; flipped so its normal points along `want` if given."""
    f = bm.faces.new([bm.verts.new(p) for p in pts])
    f.normal_update()
    if want is not None and f.normal.dot(Vector(want)) < 0:
        f.normal_flip()
    tags[f] = swatch
    return f


def quad2(bm, tags, pts, swatch, back=None):
    """A two-sided quad (front swatch, back swatch)."""
    a = face(bm, tags, pts, swatch)
    b = face(bm, tags, list(reversed(pts)), back or swatch)
    return a, b


def open_beam(bm, tags, p0, p1, w, swatch, d=None):
    """A square bar from p0 to p1 without end caps (8 triangles): lattice members, posts, ropes."""
    p0, p1 = Vector(p0), Vector(p1)
    u = (p1 - p0).normalized()
    ref = Vector((0, 0, 1)) if abs(u.z) < 0.9 else Vector((1, 0, 0))
    s = u.cross(ref).normalized() * (w / 2)
    t = s.cross(u).normalized() * ((d or w) / 2)
    ring4 = [-s - t, s - t, s + t, -s + t]
    lo = [bm.verts.new(p0 + r) for r in ring4]
    hi = [bm.verts.new(p1 + r) for r in ring4]
    out = []
    for i in range(4):
        j = (i + 1) % 4
        f = bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        f.normal_update()
        mid = (lo[i].co + lo[j].co) / 2 - p0
        if f.normal.dot(mid) < 0:
            f.normal_flip()
        tags[f] = swatch
        out.append(f)
    return out


def octagon(a, b, c=CHAMFER):
    """A rectangle +-a x +-b with chamfered corners, counter-clockwise from above."""
    return [(a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c), (-a, -b + c), (-a + c, -b), (a - c, -b)]


def band(bm, tags, pts, z0, z1, swatch, two_sided=False, inner=None, edges=None):
    """Vertical quads along a counter-clockwise polygon (outward normals), optionally with inner faces."""
    n = len(pts)
    for i in range(n) if edges is None else edges:
        (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % n]
        quad = [(x0, y0, z0), (x1, y1, z0), (x1, y1, z1), (x0, y0, z1)]
        face(bm, tags, quad, swatch, (y1 - y0, -(x1 - x0), 0))
        if two_sided:
            # The inside face 4 cm in, so the two sides never fight.
            ln = math.hypot(x1 - x0, y1 - y0) or 1.0
            ox, oy = -(y1 - y0) / ln * 0.04, (x1 - x0) / ln * 0.04
            face(bm, tags, [(x + ox, y + oy, z) for x, y, z in quad], inner or swatch, (-(y1 - y0), x1 - x0, 0))


def ngon(bm, tags, pts, z, swatch, up=True):
    return face(bm, tags, [(x, y, z) for x, y in pts], swatch, (0, 0, 1 if up else -1))


def railing(bm, tags, pts, z0, height=1.1, step=2.5, closed=False):
    """Galvanised railing along a polyline: posts every `step` m, a top and a middle rail."""
    seq = list(pts) + ([pts[0]] if closed else [])
    for (x0, y0), (x1, y1) in zip(seq, seq[1:]):
        length = math.hypot(x1 - x0, y1 - y0)
        n = max(1, int(round(length / step)))
        for i in range(n + (0 if closed else 1)):
            t = i / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            open_beam(bm, tags, (x, y, z0), (x, y, z0 + height), 0.06, "galvanised")
        for h in (height, height * 0.5):
            open_beam(bm, tags, (x0, y0, z0 + h), (x1, y1, z0 + h), 0.05, "galvanised")


def mirror_y(bm, points):
    """Mirrors a part in Y (y -> -y) keeping outward normals; points too."""
    for v in bm.verts:
        v.co.y = -v.co.y
    bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    return {k: (x, -y, z) for k, (x, y, z) in points.items()}


# --- shared station parts --------------------------------------------------------------------------------------


def pit_edges(spec):
    """Inner and outer edges of the slot a cabin hangs in (x, positive track) and how far back it reaches."""
    half = spec["width"] / 2 + 0.08
    return TRACK - half, TRACK + half, -(spec["length"] / 2 + 0.7)


def platforms(bm, tags, spec, front, back, z0, half_x, lod):
    """The boarding platform at cabin floor height: an island between the tracks, so each track has a platform edge on
    its inner side (the cabins open their doors on both sides; the outer side is the station wall), and a walkway
    behind the slots joining it to the entrance or exit. Yellow edges along the slots."""
    inner, _, pit_back = pit_edges(spec)
    z1 = PLATFORM_Z
    box(bm, tags, (-inner, pit_back, z0), (inner, front, z1), "concrete")
    box(bm, tags, (-half_x, back, z0), (half_x, pit_back, z1), "concrete")
    if lod > 0:
        return
    for s in (-1, 1):
        box(bm, tags, (s * inner, pit_back, z1), (s * (inner - 0.3), front - 0.2, z1 + 0.01), "lift-yellow")
        box(bm, tags, (s * (TRACK - spec["width"] / 2 - 0.08), pit_back, z1), (s * min(half_x, TRACK + spec["width"] / 2 + 0.08), pit_back - 0.3, z1 + 0.01), "lift-yellow")


def saddle_rails(bm, tags, y0, y1, roof_z, lod):
    """The track ropes' saddle rails through the station, level at SADDLE_Z (their top) from the stop point back, hung
    from the roof beside the ropes so the carriage runs between the hangers and the cabin hanger between the ropes.
    Returns the rope points at the stop (y = 0): the line's station support (cable-car-line: platform + hanger)."""
    pts = {}
    for s in (-1, 1):
        c = s * TRACK
        side = "L" if s < 0 else "R"
        for k, xr in enumerate((c - ROPE_HALF, c + ROPE_HALF)):
            pts[f"Saddle_{side}{k + 1}"] = (xr, 0.0, SADDLE_Z)
            box(bm, tags, (xr - 0.1, y0, SADDLE_Z - 0.25), (xr + 0.1, y1, SADDLE_Z), "galvanised")
            if lod == 0:
                xh = xr + (0.38 if xr > c else -0.38)
                for y in (y0 + 0.3, (y0 + y1) / 2, y1 - 0.3):
                    open_beam(bm, tags, (xh, y, SADDLE_Z - 0.25), (xh, y, roof_z), 0.1, STEEL)
                    box(bm, tags, (min(xh, xr) - 0.05, y - 0.08, SADDLE_Z - 0.35), (max(xh, xr) + 0.05, y + 0.08, SADDLE_Z - 0.25), STEEL)
        pts[f"Haul_{side}"] = (c, 0.0, HAUL_Z)
    return pts


def station_ropes(bm, tags, track_end, haul_turn, wheel_y, lod):
    """The ropes inside the station: track ropes from the stop back to their end (counterweight sheave or anchorage),
    the haul rope back to a deflection sheave and in to the bullwheel. The view draws the line from the stop out."""
    if lod > 0:
        return
    for s in (-1, 1):
        c = s * TRACK
        for xr in (c - ROPE_HALF, c + ROPE_HALF):
            open_beam(bm, tags, (xr, 0.0, SADDLE_Z + 0.03), (xr, track_end, SADDLE_Z + 0.03), 0.06, ROPE)
        open_beam(bm, tags, (c, 0.0, HAUL_Z), (c, haul_turn, HAUL_Z), 0.05, ROPE)
        open_beam(bm, tags, (c, haul_turn, HAUL_Z), (s * WHEEL_R, wheel_y, HAUL_Z), 0.05, ROPE)
        cylinder(bm, tags, (c, haul_turn, 0), "z", 0.5, HAUL_Z - 0.12, HAUL_Z + 0.12, 10, "galvanised")
        open_beam(bm, tags, (c, haul_turn, HAUL_Z + 0.12), (c, haul_turn, HAUL_Z + 1.6), 0.16, STEEL)


def side_walls(bm, tags, X, y0, y1, z_from, z0, eave, lod, lower, upper, posts):
    """Both long walls: a solid band from z_from to z0, big windows to eave - 1.4, a band to the eave."""
    win1 = eave - 1.4
    for s in (-1, 1):
        xo, xi = s * X, s * (X - 0.3)
        if z0 > z_from:
            box(bm, tags, (xi, y0, z_from), (xo, y1, z0), lower)
        box(bm, tags, (s * (X - 0.2), y0, z0), (s * (X - 0.1), y1, win1), "glass")
        box(bm, tags, (xi, y0, win1), (xo, y1, eave), upper)
        if lod == 0:
            n = max(2, int((y1 - y0) / 2.0))
            for i in range(n + 1):
                y = y0 + 0.15 + (y1 - y0 - 0.3) * i / n
                box(bm, tags, (xo - s * 0.16, y - 0.1, z0), (xo, y + 0.1, win1), posts)
            zm = (z0 + win1) / 2
            box(bm, tags, (xo - s * 0.14, y0, zm - 0.07), (xo, y1, zm + 0.07), posts)


def front_wall(bm, tags, X, front, z0, eave, lod, lower, upper, posts):
    """The line-side wall: a glazed pier between the two portals and narrow piers outside them (if there is room),
    a band over the portals. The portals are open from the floor to the band so the ropes and cabins pass."""
    lo, hi = TRACK - 2.4, TRACK + 2.4
    win1 = eave - 1.4
    fy0 = front - 0.3
    piers = [(-lo, lo)] + ([(hi, X), (-X, -hi)] if X - hi > 0.2 else [])
    for x0, x1 in piers:
        box(bm, tags, (x0, fy0, z0), (x1, front, z0 + 1.6), lower)
        if x1 - x0 > 1.0:
            box(bm, tags, (x0 + 0.15, fy0 + 0.1, z0 + 1.6), (x1 - 0.15, front - 0.1, win1), "glass")
            if lod == 0:
                for x in (x0 + 0.1, x1 - 0.1, (x0 + x1) / 2):
                    box(bm, tags, (x - 0.12, front - 0.05, z0 + 1.6), (x + 0.12, front, win1), posts)
        else:
            box(bm, tags, (x0, fy0, z0 + 1.6), (x1, front, win1), lower)
        box(bm, tags, (x0, fy0, win1), (x1, front, eave), upper)
    for s in (-1, 1):
        box(bm, tags, (s * lo, fy0, eave - 0.6), (s * min(hi, X), front, eave), upper)


# --- base station ----------------------------------------------------------------------------------------------

# Base station frame = CableCarLine's base point: the origin is the base platform end (where a cabin stops, the
# line's distance 0) on the line centre at ground level; +Y up the line. The footprint is 30 m along the line from
# y = BASE_AHEAD - BASE_LENGTH to y = BASE_AHEAD and 18 m across (CableCarLayout.Base*).
BASE_LENGTH, BASE_WIDTH, BASE_AHEAD = 30.0, 18.0, 8.0
TOP_LENGTH, TOP_WIDTH, TOP_AHEAD = 24.0, 16.0, 6.0
ENTRANCE_BEHIND_BASE, EXIT_BEYOND_TOP = 10.0, 8.0     # LiftEnds
BULLWHEEL_BASE_Y = -11.5
HAUL_TURN_BASE_Y = -9.0


def base_station(kind, lod=0):
    """Boarding hall with large windows over the island platform, saddle rails, a name board on the front gable; the
    drive room behind with the 4 m bullwheel on its open machinery deck over the entrance passage; a counterweight
    shaft per track either side of the entrance at the back, where the queue comes in (under a canopy, between queue
    rails) and walks up a ramp to the platform."""
    spec = TYPES[kind]
    bm, tags, pts = bmesh.new(), {}, {}
    X = BASE_WIDTH / 2 - 0.4                 # walls; the roofs overhang to the footprint edge
    F = BASE_AHEAD - 0.4                     # hall front wall
    B = -8.0                                 # hall back wall
    back = BASE_AHEAD - BASE_LENGTH          # footprint back (-22)
    eave = 11.0
    box(bm, tags, (-X, back + 0.3, -0.3), (X, F, 0.0), "concrete")
    platforms(bm, tags, spec, F - 0.3, B + 0.3, 0.0, X - 0.3, lod)
    side_walls(bm, tags, X, B, F, 0.0, 2.2, eave, lod, "stone", "timber", "timber-dark")
    front_wall(bm, tags, X, F, 0.0, eave, lod, "stone", "timber", "timber-dark")
    # Back wall with the doorway from the entrance passage.
    box(bm, tags, (-X, B, 0.0), (-1.6, B + 0.3, eave), "timber")
    box(bm, tags, (1.6, B, 0.0), (X, B + 0.3, eave), "timber")
    box(bm, tags, (-1.6, B, PLATFORM_Z + 2.4), (1.6, B + 0.3, eave), "timber")
    ridge = ck._gable(bm, tags, -X, X, B, F, eave, pitch_deg=15.0, over=0.4, along="y", t=0.25)
    face(bm, tags, [(-X, F, eave), (X, F, eave), (0, F, ridge)], "timber", (0, 1, 0))
    # Name board on the front gable: white board, red band, white lettering bars.
    box(bm, tags, (-3.6, F, eave + 0.2), (3.6, F + 0.12, eave + 1.6), "snow")
    box(bm, tags, (-3.3, F + 0.12, eave + 0.4), (3.3, F + 0.18, eave + 1.4), CABLE_RED)
    if lod == 0:
        for i in range(5):
            x = -2.4 + i * 1.2
            box(bm, tags, (x - 0.35, F + 0.18, eave + 0.65), (x + 0.35, F + 0.22, eave + 1.15), "snow")
    pts.update(saddle_rails(bm, tags, -6.5, 0.4, eave, lod))
    for s in (-1, 1):
        pts[f"Stop_{'L' if s < 0 else 'R'}"] = (s * TRACK, 0.0, PLATFORM_Z)

    # Drive room: closed ground floor either side of the entrance passage, open machinery deck under a gable roof.
    d0, d1 = -15.0, B
    deck = 6.0
    for x0, x1 in ((-X, -2.0), (2.0, X)):
        box(bm, tags, (x0, d0, 0.0), (x1, d1, deck), "concrete")
    box(bm, tags, (-2.0, d0, deck - 0.5), (2.0, d1, deck), "concrete")
    droof = 11.4
    ck._gable(bm, tags, -X, X, d0, d1, droof, pitch_deg=15.0, over=0.4, along="y", t=0.22)
    cols = [(-X + 0.2, d0 + 0.2), (X - 0.2, d0 + 0.2), (-X + 0.2, d1 - 0.2), (X - 0.2, d1 - 0.2)]
    for x, y in cols:
        box(bm, tags, (x - 0.2, y - 0.2, deck), (x + 0.2, y + 0.2, droof), STEEL)
    box(bm, tags, (-X - 0.1, d0, droof - 0.6), (X + 0.1, d1, droof), "timber")
    pts["Bullwheel"] = (0.0, BULLWHEEL_BASE_Y, HAUL_Z)
    if lod == 0:
        railing(bm, tags, [(-X + 0.1, d1), (-X + 0.1, d0 + 0.1), (X - 0.1, d0 + 0.1), (X - 0.1, d1)], deck, step=2.4)
        for s in (-1, 1):
            for y in (d0 + 2.0, d0 + 5.0):
                box(bm, tags, (s * X - 0.06, y - 1.0, 2.0), (s * X + 0.06, y + 1.0, 4.2), "glass")
        # Gearbox and motor under the wheel hub, the drive shaft up to the hub.
        box(bm, tags, (-1.0, BULLWHEEL_BASE_Y - 1.0, deck), (1.0, BULLWHEEL_BASE_Y + 1.0, deck + 1.2), STEEL)
        cylinder(bm, tags, (0, BULLWHEEL_BASE_Y, 0), "z", 0.25, deck + 1.2, HAUL_Z - 0.3, 8, "steel")
        cylinder(bm, tags, (0, BULLWHEEL_BASE_Y, deck + 0.6), "x", 0.55, 1.0, 3.4, 12, "motor-green")
        box(bm, tags, (3.4, BULLWHEEL_BASE_Y - 0.5, deck), (3.9, BULLWHEEL_BASE_Y + 0.5, deck + 1.1), "motor-green")
    else:
        box(bm, tags, (-1.0, BULLWHEEL_BASE_Y - 1.0, deck), (1.0, BULLWHEEL_BASE_Y + 1.0, HAUL_Z - 0.3), STEEL)

    # Counterweight shafts at the back, one per track, the ropes over a sheave and down to the weight, seen through
    # slots in the outer and back faces.
    s0, s1 = back + 0.4, d0
    top = 15.0
    sheave_y = s1 - 1.2
    for s in (-1, 1):
        c = s * TRACK
        xi, xo = s * 3.6, s * X
        lo_x, hi_x = min(xi, xo), max(xi, xo)
        slot0, slot1 = 1.6, 12.6
        box(bm, tags, (xi, s0, 0.0), (xi + s * 0.4, s1, top), "concrete")                 # inner wall
        box(bm, tags, (lo_x, s1 - 0.4, 0.0), (hi_x, s1, top), "concrete")                 # front wall
        if lod > 0:
            box(bm, tags, (lo_x, s0, 0.0), (hi_x, s1 - 0.4, top), "concrete")
        else:
            box(bm, tags, (xo - s * 0.4, s0, 0.0), (xo, s0 + 0.9, top), "concrete")      # outer wall round the slot
            box(bm, tags, (xo - s * 0.4, s1 - 1.3, 0.0), (xo, s1 - 0.4, top), "concrete")
            box(bm, tags, (xo - s * 0.4, s0 + 0.9, 0.0), (xo, s1 - 1.3, slot0), "concrete")
            box(bm, tags, (xo - s * 0.4, s0 + 0.9, slot1), (xo, s1 - 1.3, top), "concrete")
            box(bm, tags, (lo_x, s0, 0.0), (c - 0.8, s0 + 0.4, top), "concrete")          # back wall round the slot
            box(bm, tags, (c + 0.8, s0, 0.0), (hi_x, s0 + 0.4, top), "concrete")
            box(bm, tags, (c - 0.8, s0, 0.0), (c + 0.8, s0 + 0.4, slot0), "concrete")
            box(bm, tags, (c - 0.8, s0, slot1), (c + 0.8, s0 + 0.4, top), "concrete")
            box(bm, tags, (c - 1.3, s0 + 0.6, 1.8), (c + 1.3, s1 - 2.4, 4.4), "counterweight")
            box(bm, tags, (c - 0.15, s0 + 0.8, 4.4), (c + 0.15, s1 - 2.4, 4.7), STEEL)
            cylinder(bm, tags, (0, sheave_y, SADDLE_Z - 1.0), "x", 1.0, c - 0.9, c + 0.9, 12, "galvanised")
            for xr in (c - ROPE_HALF, c + ROPE_HALF):
                open_beam(bm, tags, (xr, sheave_y - 1.0, SADDLE_Z - 1.0), (xr, sheave_y - 1.0, 4.7), 0.06, ROPE)
        ck._gable(bm, tags, lo_x, hi_x, s0, s1, top, pitch_deg=25.0, over=0.3, along="y", t=0.2)
    box(bm, tags, (-X, back + 0.3, -0.3), (X, s1, 0.0), "concrete")
    station_ropes(bm, tags, sheave_y, HAUL_TURN_BASE_Y, BULLWHEEL_BASE_Y, lod)

    # Entrance at the back between the shafts: canopy, sign, queue rails, a ramp up the passage to the platform.
    hexa(bm, tags, [(-1.9, s1, 0.0), (1.9, s1, 0.0), (1.9, B, 0.0), (-1.9, B, 0.0),
                    (-1.9, s1, 0.05), (1.9, s1, 0.05), (1.9, B, PLATFORM_Z), (-1.9, B, PLATFORM_Z)], "concrete")
    ck._gable(bm, tags, -3.2, 3.2, s0, s1, 3.6, pitch_deg=20.0, over=0.0, along="y", t=0.18)
    box(bm, tags, (-1.6, s0 - 0.05, 4.0), (1.6, s0 + 0.1, 5.0), CABLE_RED)
    for x in (-3.0, 3.0):
        box(bm, tags, (x - 0.12, s0 + 0.2, 0.0), (x + 0.12, s0 + 0.44, 3.6), "timber-dark")
    pts["Entrance"] = (0.0, back - ENTRANCE_BEHIND_BASE, 0.0)
    if lod == 0:
        for x in (-1.0, 1.0):
            railing(bm, tags, [(x, s0 + 0.2), (x, s1 - 0.3)], 0.0, height=1.0, step=2.0)
    return bm, tags, pts


CABLE_RED = CABIN


# --- top station -----------------------------------------------------------------------------------------------

# Top station frame = CableCarLine's top point: the origin is the top platform end (where a cabin stops) on the line
# centre at the deck bottom, which is the ground there (the plinth Unity generates goes down from the deck's outline);
# +Y continues the line. Footprint: 24 m along from y = -TOP_AHEAD to y = TOP_LENGTH - TOP_AHEAD, 16 m across. Built
# below with the line towards +Y (front at +TOP_AHEAD), then mirrored.
BULLWHEEL_TOP_Y = -5.0      # before mirroring (+5.0 in the exported frame)
HAUL_TURN_TOP_Y = -3.0


def top_station(kind, lod=0):
    """Top station on its concrete deck (Unity adds the plinth below): the island platform, saddle rails ending at the
    track rope anchorage (a concrete block and drum per track), the 4 m return wheel, the hall's open cabin bays under
    glazed skirts, a flat roof that is the viewing terrace (railing, binoculars, stair house) and the back terrace with
    the exit door and steps down to the deck bottom."""
    spec = TYPES[kind]
    bm, tags, pts = bmesh.new(), {}, {}
    X = TOP_WIDTH / 2
    F = TOP_AHEAD                            # deck front (the line side)
    back = TOP_AHEAD - TOP_LENGTH            # deck back (-18)
    B = -12.0                                # hall back wall; the terrace behind it
    deck = 0.3
    eave = 11.0
    box(bm, tags, (-X, back, 0.0), (X, F, deck), "concrete")
    platforms(bm, tags, spec, F - 0.3, B + 0.3, deck, X - 0.3, lod)
    # Cabin bays: the long sides are open below a glazed skirt that clears the cabin roofs (the 16 m footprint leaves
    # no room for a wall beside the cabins); closed walls behind the bays.
    bay = -(spec["length"] / 2 + 0.8)
    side_walls(bm, tags, X, bay, F, PLATFORM_Z + ROOF_TOP + 0.6, PLATFORM_Z + ROOF_TOP + 0.6, eave, lod, "concrete", "cladding", STEEL)
    side_walls(bm, tags, X - 0.0, B, bay, deck, PLATFORM_Z + 1.4, eave, lod, "concrete", "cladding", STEEL)
    front_wall(bm, tags, X, F, deck, eave, lod, "concrete", "cladding", STEEL)
    box(bm, tags, (-X, B, deck), (-1.4, B + 0.3, eave), "concrete")
    box(bm, tags, (1.4, B, deck), (X, B + 0.3, eave), "concrete")
    box(bm, tags, (-1.4, B, PLATFORM_Z + 2.4), (1.4, B + 0.3, eave), "concrete")
    box(bm, tags, (-1.3, B - 0.02, PLATFORM_Z), (1.3, B + 0.05, PLATFORM_Z + 2.4), "cab-glass")  # exit doors
    # Flat roof = the viewing terrace, snow-collecting, with a railing all round, the stair house and binoculars.
    box(bm, tags, (-X, B, eave), (X, F, eave + 0.4), "concrete", top=ROOF)
    roof = eave + 0.4
    box(bm, tags, (-X, B, roof), (-X + 3.0, B + 3.2, roof + 2.6), "concrete", top=ROOF)
    box(bm, tags, (-3.6, F - 0.3, roof), (3.6, F - 0.1, roof + 1.4), "snow")      # name board on the front edge
    box(bm, tags, (-3.3, F - 0.1, roof + 0.2), (3.3, F - 0.04, roof + 1.2), CABLE_RED)
    if lod == 0:
        railing(bm, tags, [(-X + 3.0, B + 0.2), (X - 0.2, B + 0.2), (X - 0.2, F - 0.2), (3.8, F - 0.2)], roof)
        railing(bm, tags, [(-3.8, F - 0.2), (-X + 0.2, F - 0.2), (-X + 0.2, B + 3.2)], roof)
        for i in range(5):
            x = -2.4 + i * 1.2
            box(bm, tags, (x - 0.35, F - 0.04, roof + 0.45), (x + 0.35, F, roof + 0.95), "snow")
        box(bm, tags, (-X + 2.95, B + 0.9, roof), (-X + 3.05, B + 2.3, roof + 2.2), "cab-glass")
        for x in (-6.5, 6.5):
            open_beam(bm, tags, (x, F - 1.2, roof), (x, F - 1.2, roof + 1.1), 0.1, STEEL)
            box(bm, tags, (x - 0.25, F - 1.4, roof + 1.1), (x + 0.25, F - 0.9, roof + 1.4), "rental-blue")
    pts.update(saddle_rails(bm, tags, -6.8, 0.4, eave, lod))
    for s in (-1, 1):
        pts[f"Stop_{'L' if s < 0 else 'R'}"] = (s * TRACK, 0.0, PLATFORM_Z)

    # Track rope anchorage: per track a concrete block and a drum the two ropes wrap round, behind the slot.
    drum_y = -8.4
    for s in (-1, 1):
        c = s * TRACK
        box(bm, tags, (c - 1.4, drum_y - 1.1, PLATFORM_Z), (c + 1.4, drum_y + 1.1, SADDLE_Z - 1.6), "concrete")
        cylinder(bm, tags, (0, drum_y, SADDLE_Z - 1.0), "x", 1.0, c - 1.0, c + 1.0, 14 if lod == 0 else 6, "galvanised")
    pts["Bullwheel"] = (0.0, BULLWHEEL_TOP_Y, HAUL_Z)
    box(bm, tags, (-0.4, BULLWHEEL_TOP_Y - 0.4, HAUL_Z + 0.3), (0.4, BULLWHEEL_TOP_Y + 0.4, eave), STEEL)  # wheel hanger
    station_ropes(bm, tags, drum_y + 1.0, HAUL_TURN_TOP_Y, BULLWHEEL_TOP_Y, lod)

    # Back terrace at platform level behind the hall, with railings, and the exit steps down to the deck bottom.
    box(bm, tags, (-X, back + 1.6, deck), (X, B, PLATFORM_Z), "deck-timber")
    for i in range(4):
        y1 = back + 1.6 - 0.4 * i
        box(bm, tags, (-1.6, y1 - 0.4, 0.0), (1.6, y1, PLATFORM_Z - 0.25 * i), "concrete")
    if lod == 0:
        railing(bm, tags, [(-1.8, back + 1.6), (-X + 0.1, back + 1.6), (-X + 0.1, B)], PLATFORM_Z)
        railing(bm, tags, [(1.8, back + 1.6), (X - 0.1, back + 1.6), (X - 0.1, B)], PLATFORM_Z)
        for x in (-5.0, 5.0):  # benches
            box(bm, tags, (x - 0.9, back + 2.2, PLATFORM_Z + 0.4), (x + 0.9, back + 2.6, PLATFORM_Z + 0.48), "timber")
            box(bm, tags, (x - 0.8, back + 2.3, PLATFORM_Z), (x + 0.8, back + 2.5, PLATFORM_Z + 0.4), STEEL)
    pts["Exit"] = (0.0, back - EXIT_BEYOND_TOP, 0.0)
    # Plinth outline: the deck's bottom corners (Unity skirts it down to the terrain).
    for i, (x, y) in enumerate(((-X, back), (X, back), (X, F), (-X, F))):
        pts[f"Plinth_{i + 1}"] = (x, y, 0.0)
    pts = mirror_y(bm, pts)
    return bm, tags, pts


# --- bullwheel -------------------------------------------------------------------------------------------------


def bullwheel(lod=0):
    """Horizontal haul rope wheel, groove radius WHEEL_R (4 m across) at z = 0 (pivot = wheel centre); the view spins it."""
    bm, tags = bmesh.new(), {}
    r = WHEEL_R
    seg = 24 if lod == 0 else 8
    ring(bm, tags, (0, 0), r - 0.22, r + 0.08, -0.14, 0.14, seg, "galvanised")
    spokes = 6 if lod == 0 else 2
    for i in range(spokes):
        a = math.pi * i / spokes
        p = ((r - 0.25) * math.cos(a), (r - 0.25) * math.sin(a), 0.0)
        beam(bm, tags, p, (-p[0], -p[1], 0.0), 0.2, STEEL, 0.24)
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.6, -0.4, 0.4, 12, "steel")
    return bm, tags, {}


# --- towers ----------------------------------------------------------------------------------------------------


def _lattice(bm, tags, z0, z1, lod, half=TOWER_HALF, braces=True):
    """A square lattice shaft from z0 to z1: corner legs, a ring at the bottom, X bracing on every face."""
    corners = [(half, half), (-half, half), (-half, -half), (half, -half)]
    if lod > 0:
        band(bm, tags, corners, z0, z1, STEEL)
        return
    for x, y in corners:
        open_beam(bm, tags, (x, y, z0), (x, y, z1), 0.28, STEEL)
    for (x0, y0), (x1, y1) in zip(corners, corners[1:] + corners[:1]):
        open_beam(bm, tags, (x0, y0, z0 + 0.1), (x1, y1, z0 + 0.1), 0.14, STEEL)
        if braces:
            open_beam(bm, tags, (x0, y0, z0 + 0.1), (x1, y1, z1 - 0.1), 0.1, STEEL)
            open_beam(bm, tags, (x1, y1, z0 + 0.1), (x0, y0, z1 - 0.1), 0.1, STEEL)


def tower_foot(lod=0):
    """Four concrete feet under the legs (the foundation, standing on the ground at the tower axis)."""
    bm, tags = bmesh.new(), {}
    if lod > 0:
        box(bm, tags, (-TOWER_HALF - 0.7, -TOWER_HALF - 0.7, -0.5), (TOWER_HALF + 0.7, TOWER_HALF + 0.7, 0.4), "concrete")
        return bm, tags, {}
    for x in (-TOWER_HALF, TOWER_HALF):
        for y in (-TOWER_HALF, TOWER_HALF):
            box(bm, tags, (x - 0.7, y - 0.7, -0.5), (x + 0.7, y + 0.7, 0.4), "concrete")
            box(bm, tags, (x - 0.3, y - 0.3, 0.4), (x + 0.3, y + 0.3, 0.55), STEEL)
    return bm, tags, {}


def tower_section(lod=0):
    """One 5 m lattice section (stacked from the ground up, never scaled)."""
    bm, tags = bmesh.new(), {}
    _lattice(bm, tags, 0.0, SECTION, lod)
    return bm, tags, {}


def tower_head(lod=0):
    """The top 5 m of lattice, the shaft continued above the saddle line to a gantry across both tracks, and per
    track two posts either side of the track carrying a saddle shoe under each track rope (top at z = 0) and a
    roller battery under the haul rope. The carriage passes between the posts, the hanger between the saddles,
    the cabin beside the shaft. Pivot = the saddle line on the tower axis."""
    bm, tags, pts = bmesh.new(), {}, {}
    gantry = 2.2
    _lattice(bm, tags, -HEAD_DROP, 0.0, lod)
    _lattice(bm, tags, 0.0, gantry, lod, braces=lod == 0)
    box(bm, tags, (-TRACK - 1.6, -0.45, gantry), (TRACK + 1.6, 0.45, gantry + 0.55), STEEL)
    if lod == 0:
        for s in (-1, 1):
            open_beam(bm, tags, (s * TOWER_HALF, 0.0, -1.5), (s * (TRACK - 1.8), 0.0, gantry), 0.2, STEEL)
        box(bm, tags, (-TRACK - 1.6, -1.2, gantry + 0.55), (TRACK + 1.6, -0.45, gantry + 0.62), "galvanised")  # catwalk
    for s in (-1, 1):
        c = s * TRACK
        side = "L" if s < 0 else "R"
        for k, (xp, xr) in enumerate(((c - 1.0, c - ROPE_HALF), (c + 1.0, c + ROPE_HALF))):
            if lod == 0:
                box(bm, tags, (xp - 0.12, -0.3, -0.4), (xp + 0.12, 0.3, gantry), STEEL)
                box(bm, tags, (min(xp, xr) - 0.1, -0.3, -0.4), (max(xp, xr) + 0.1, 0.3, -0.22), STEEL)
                # Saddle shoe: level over the tower, curving down at both ends.
                box(bm, tags, (xr - 0.12, -0.8, -0.22), (xr + 0.12, 0.8, 0.0), "galvanised")
                for d in (-1, 1):
                    hexa(bm, tags, [(xr - 0.12, d * 0.8, -0.22), (xr + 0.12, d * 0.8, -0.22),
                                    (xr + 0.12, d * 1.8, -0.32), (xr - 0.12, d * 1.8, -0.32),
                                    (xr - 0.12, d * 0.8, 0.0), (xr + 0.12, d * 0.8, 0.0),
                                    (xr + 0.12, d * 1.8, -0.1), (xr - 0.12, d * 1.8, -0.1)], "galvanised")
            else:
                box(bm, tags, (xp - 0.15, -0.3, -0.4), (xp + 0.15, 0.3, gantry), STEEL)
                box(bm, tags, (xr - 0.12, -1.6, -0.22), (xr + 0.12, 1.6, 0.0), "galvanised")
        # Haul rope rollers on a beam hung from the gantry beside the rope.
        if lod == 0:
            for y in (-1.3, 1.3):
                open_beam(bm, tags, (c + 0.28, y, gantry), (c + 0.28, y, HAUL_ABOVE - 0.3), 0.1, STEEL)
            box(bm, tags, (c - 0.1, -1.4, HAUL_ABOVE - 0.36), (c + 0.34, 1.4, HAUL_ABOVE - 0.28), STEEL)
            for i in range(4):
                y = -0.9 + 0.6 * i
                cylinder(bm, tags, (0, y, HAUL_ABOVE - 0.14), "x", 0.12, c - 0.08, c + 0.08, 6, "tyre", caps=False)
        else:
            box(bm, tags, (c - 0.1, -1.4, HAUL_ABOVE - 0.36), (c + 0.1, 1.4, HAUL_ABOVE - 0.02), STEEL)
    pts = {}
    for s in (-1, 1):
        c = s * TRACK
        side = "L" if s < 0 else "R"
        pts[f"Saddle_{side}1"] = (c - ROPE_HALF, 0.0, 0.0)
        pts[f"Saddle_{side}2"] = (c + ROPE_HALF, 0.0, 0.0)
        pts[f"Haul_{side}"] = (c, 0.0, HAUL_ABOVE)
    return bm, tags, pts


# --- cabins ----------------------------------------------------------------------------------------------------


def door_centres(spec):
    """Door centres along Y on each long side: one in the middle, or two at the quarter points."""
    L = spec["length"]
    return [0.0] if spec["doors"] == 1 else [-L / 4, L / 4]


def _long_side_pieces(spec, y0, y1):
    """The wall pieces (y_from, y_to) of a long side between y0 and y1 with the door openings left out, and the
    door openings."""
    doors = [(c - DOOR_W / 2, c + DOOR_W / 2) for c in door_centres(spec)]
    pieces, y = [], y0
    for d0, d1 in doors:
        pieces.append((y, d0))
        y = d1
    pieces.append((y, y1))
    return pieces, doors


def _split(a, b, step):
    n = max(1, int(math.ceil(abs(b - a) / step - 1e-6)))
    return [a + (b - a) * i / n for i in range(n + 1)]


def cabin_body(kind, lod=0):
    """The cabin without its door leaves: floor, painted lower walls, glazing (COVER), roof band and roof, the hanger
    from the roof up to the carriage, and the carriage with its wheels on the track ropes and the haul rope clamps."""
    spec = TYPES[kind]
    bm, tags, pts = bmesh.new(), {}, {}
    a, b = spec["width"] / 2, spec["length"] / 2
    oct_ = octagon(a, b)
    # Floor slab: walkable top (the floor area), underframe sides and bottom.
    ngon(bm, tags, oct_, 0.0, "slate")
    ngon(bm, tags, oct_, -FLOOR_T, STEEL, up=False)
    band(bm, tags, oct_, -FLOOR_T, 0.0, STEEL)
    # Walls: the long sides (edges 0 and 4) in pieces around the doors; the rest whole.
    y0, y1 = -b + CHAMFER, b - CHAMFER
    pieces, doors = _long_side_pieces(spec, y0, y1)
    walls = []  # (p0, p1) counter-clockwise
    for s in (1, -1):
        for p0, p1 in pieces:
            walls.append(((s * a, s * p0), (s * a, s * p1)) if s > 0 else ((-a, -p0), (-a, -p1)))
    for i in (1, 2, 3, 5, 6, 7):
        walls.append((oct_[i], oct_[(i + 1) % 8]))
    for (x0, y0_), (x1, y1_) in walls:
        seg = [(x0, y0_), (x1, y1_)]
        band(bm, tags, seg + [], 0.0, WALL_LOW, CABIN, two_sided=True, inner="cladding", edges=[0])
        face(bm, tags, [(x0, y0_, WALL_LOW), (x1, y1_, WALL_LOW), (x1, y1_, GLASS_TOP), (x0, y0_, GLASS_TOP)], COVER)
    band(bm, tags, oct_, GLASS_TOP, ROOF_TOP - 0.2, CABIN, two_sided=True, inner="cladding")
    ngon(bm, tags, oct_, CEILING, "cladding", up=False)
    roof = octagon(a - 0.05, b - 0.05, CHAMFER)
    band(bm, tags, roof, ROOF_TOP - 0.2, ROOF_TOP, "cladding")
    ngon(bm, tags, roof, ROOF_TOP, "cladding")
    if lod == 0:
        # Window posts: at every corner, the door jambs and every <= 1.5 m along the walls; a sill rail.
        posts = set()
        for (x0, y0_), (x1, y1_) in walls:
            n = max(1, int(math.ceil(math.hypot(x1 - x0, y1_ - y0_) / 1.5 - 1e-6)))
            for i in range(n + 1):
                t = i / n
                posts.add((round(x0 + (x1 - x0) * t, 3), round(y0_ + (y1_ - y0_) * t, 3)))
        for x, y in posts:
            open_beam(bm, tags, (x, y, WALL_LOW - 0.05), (x, y, GLASS_TOP + 0.02), 0.09, FRAME)
        for (x0, y0_), (x1, y1_) in walls:
            open_beam(bm, tags, (x0, y0_, WALL_LOW), (x1, y1_, WALL_LOW), 0.08, FRAME)
        # Bumper rail round the floor edge.
        for i in range(8):
            (x0, y0_), (x1, y1_) = oct_[i], oct_[(i + 1) % 8]
            open_beam(bm, tags, (x0, y0_, -0.2), (x1, y1_, -0.2), 0.12, "galvanised")
    # Hanger: two arms from the carriage down between the track ropes to a yoke on the roof.
    top_z = HANGER + 0.05
    yoke_z = ROOF_TOP + 0.9
    arm_w = 0.16 if lod == 0 else 0.3
    for d in ((-0.35, 0.35) if lod == 0 else (0.0,)):
        beam(bm, tags, (0, d, top_z), (0, d, yoke_z), arm_w, STEEL)
    if lod == 0:
        for sx in (-1, 1):
            for sy in (-1, 1):
                beam(bm, tags, (0, sy * 0.35, yoke_z), (sx * (a - 0.5), sy * b * 0.45, ROOF_TOP), 0.14, STEEL)
        box(bm, tags, (-0.3, -0.6, yoke_z - 0.15), (0.3, 0.6, yoke_z + 0.15), STEEL)
    else:
        box(bm, tags, (-(a - 0.5), -b * 0.45, ROOF_TOP), (a - 0.5, b * 0.45, ROOF_TOP + 0.3), STEEL)
    # Carriage on the track ropes: wheels on each rope, side frames, top body, haul rope clamps at both ends.
    lc = spec["carriage"]
    wr = 0.22
    wz = HANGER + wr + 0.03
    if lod == 0:
        n = spec["wheels"]
        for xr in (-ROPE_HALF, ROPE_HALF):
            for i in range(n):
                y = -lc / 2 + 0.35 + (lc - 0.7) * i / (n - 1)
                cylinder(bm, tags, (0, y, wz), "x", wr, xr - 0.06, xr + 0.06, 8, "tyre", caps=False)
            sx = 1 if xr > 0 else -1
            box(bm, tags, (xr + sx * 0.08, -lc / 2, HANGER + 0.1), (xr + sx * 0.14, lc / 2, HANGER + 0.55), STEEL)
        box(bm, tags, (-0.75, -lc / 2 + 0.2, HANGER + 0.55), (0.75, lc / 2 - 0.2, HANGER + 0.8), CABIN)
        box(bm, tags, (-0.3, -0.5, HANGER + 0.05), (0.3, 0.5, HANGER + 0.55), STEEL)  # hanger pin housing
        for d in (-1, 1):
            box(bm, tags, (-0.1, d * (lc / 2 - 0.5), HANGER + 0.8), (0.1, d * (lc / 2 - 0.2), HAUL_ABOVE + HANGER + 0.05), "galvanised")
    else:
        box(bm, tags, (-0.75, -lc / 2, HANGER + 0.05), (0.75, lc / 2, HANGER + 0.8), CABIN)
    pts["Hanger"] = (0.0, 0.0, HANGER)
    for i, p in enumerate(standing_points(kind)):
        pts[f"Stand_{i + 1:03d}"] = p
    return bm, tags, pts


def doors(kind, open_, lod=0):
    """The door leaves of both long sides: per door two 0.9 m leaves, painted lower panel, glass pane, top rail.
    Closed they fill the opening in the wall plane; open they have slid 0.9 m apart, 0.1 m outside the wall."""
    spec = TYPES[kind]
    bm, tags = bmesh.new(), {}
    a = spec["width"] / 2
    leaf = DOOR_W / 2
    for s in (-1, 1):
        x = s * (a + (0.1 if open_ else 0.0))
        for c in door_centres(spec):
            for d in (-1, 1):
                y_in = c + d * (leaf if open_ else 0.0)
                y0, y1 = sorted((y_in, y_in + d * leaf))
                if lod == 0:
                    box(bm, tags, (x - 0.03, y0 + 0.02, 0.02), (x + 0.03, y1 - 0.02, WALL_LOW), CABIN)
                    quad2(bm, tags, [(x, y0 + 0.04, WALL_LOW), (x, y1 - 0.04, WALL_LOW), (x, y1 - 0.04, GLASS_TOP - 0.06),
                                     (x, y0 + 0.04, GLASS_TOP - 0.06)], COVER)
                    box(bm, tags, (x - 0.04, y0 + 0.02, GLASS_TOP - 0.08), (x + 0.04, y1 - 0.02, GLASS_TOP - 0.01), FRAME)
                    ye = y1 - 0.04 if d > 0 else y0 + 0.04
                    open_beam(bm, tags, (x, ye, WALL_LOW), (x, ye, GLASS_TOP - 0.08), 0.06, FRAME)
                else:
                    face(bm, tags, [(x, y0, 0.02), (x, y1, 0.02), (x, y1, WALL_LOW), (x, y0, WALL_LOW)], CABIN, (s, 0, 0))
                    face(bm, tags, [(x, y0, WALL_LOW), (x, y1, WALL_LOW), (x, y1, GLASS_TOP), (x, y0, GLASS_TOP)], COVER, (s, 0, 0))
    return bm, tags, {}


def standing_points(kind):
    """One standing point per person on the floor: a grid over the inside (0.35 m from the side walls, 0.45 m from
    the ends) with rows across and columns along, the few spare cells left out at the corners."""
    spec = TYPES[kind]
    n = spec["people"]
    w = spec["width"] - 0.7
    length = spec["length"] - 0.9
    best = None
    for r in range(3, 12):
        c = int(math.ceil(n / r))
        extra = r * c - n
        if extra > 4:
            continue
        err = abs((w / r) - (length / c))
        if best is None or err < best[0]:
            best = (err, r, c)
    _, r, c = best
    cells = [(i, j) for j in range(c) for i in range(r)]
    corners = [(0, 0), (r - 1, c - 1), (r - 1, 0), (0, c - 1)]
    drop = set(corners[: r * c - n])
    out = []
    for i, j in cells:
        if (i, j) in drop:
            continue
        x = -w / 2 + w * (i + 0.5) / r
        y = -length / 2 + length * (j + 0.5) / c
        out.append((round(x, 4), round(y, 4), 0.0))
    return out


def floor_area(kind):
    spec = TYPES[kind]
    return spec["length"] * spec["width"] - 2 * CHAMFER ** 2
