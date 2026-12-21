"""Aerial cable car kit at the look-and-feel detail level (game-art-detail-cable-cars design D1-D7; look-and-feel §7.2):
base and top stations, the haul rope bullwheel, lattice tower pieces and a cabin per size with its carriage, hanger,
doors and standing points, on the foundation's detail kit (`dk`), the shared lift-station kit (`lsk`: concrete base,
frame members, housings, lathe, railings, ramps, maze, lift sign) and the detachable kit (`dtk`: the glazed operator
cabin used as the control cabin, the flat Heavy cap).

Run inside Blender with art/blender, art/blender/lifts, art/blender/lifts/chair, art/blender/lifts/detachable and
art/blender/lifts/cablecar on sys.path. Every part function returns (bmesh, points, sign): detail-kit bmeshes whose
faces carry a (swatch, kind[, roof]) tag; faces flagged in COVER_LAYER go to the shared tinted glass MogulCoverGlass
(the cabin window band and the door panes); `points` are named marker positions the build script turns into child
empties (saddles, stop points, standing points, ...); `sign` is the lift sign's digit bmesh (stations) or None.

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), X across the line, Z up.
- Tracks: two tracks TRACK_SPACING (12 m) apart, centred on x = +-6. Each track has two track ropes ROPE_HALF (0.5 m)
  either side of its centre and the haul rope HAUL_ABOVE (1.2 m) above the track ropes on the track centre.
- Cabin path: the cabin floor. The carriage runs on the track ropes HANGER (6 m) above the floor.
- Stations (matching CableCarLine / CableCarLayout): the pivot is the line point, the platform end where a cabin stops,
  on the line centre at station ground; a cabin stops with its floor centre at (+-6, 0, PLATFORM_Z = 1 m) and the
  track rope saddle point is right above it at (+-6 +-0.5, 0, PLATFORM_Z + HANGER = 7 m). The base stands on the
  ground, the line leaves towards +Y; footprint y -22..+8, x +-9. The top's pivot is the bottom of its concrete deck
  (the top of the plinth Unity generates), the line arrives from -Y; footprint and deck y -6..+18, x +-8.
- Bullwheel: horizontal, groove radius WHEEL_R (4 m across), pivot = wheel centre at haul rope height.
- Towers: Tower_Foot and Tower_Section (5 m lattice of angle profiles with the ladder inside, stacked, never scaled)
  stand on the ground at the tower axis; Tower_Head's pivot is the saddle line on the tower axis, its lattice starts
  HEAD_DROP (5 m) below. A tower of height h (15-60 m) has (h - 5) / 5 sections.
- Cabins: pivot at the floor centre, long axis along Y, doors on both long sides (+-X). Carriage wheels sit on the
  track ropes at z = HANGER (+-ROPE_HALF in x). Doors are separate parts (Doors_Closed / Doors_Open) in the cabin
  frame. Standing points Stand_001..n on the floor (z = 0).

Night: nothing on a cable car is lit; station glazing is the dark `cab-glass` swatch (glass kind) and every night tag
a detail-kit part adds is cleared (lsk.unlit).
"""
import math

import bmesh
from mathutils import Matrix, Vector

import detach_kit as dtk
import detail_kit as dk
import lift_station_kit as lsk

COVER_LAYER = "mogul_cover"
COVER_MATERIAL = "MogulCoverGlass"
COVER_TAG = ("cab-glass", "plain")       # replaced by MogulCoverGlass; never the glazing swatch (nothing lit at night)

TRACK = 6.0
TRACK_SPACING = 2 * TRACK
ROPE_HALF = 0.5
HAUL_ABOVE = 1.2
HANGER = 6.0
PLATFORM_Z = 1.0
SADDLE_Z = PLATFORM_Z + HANGER
HAUL_Z = SADDLE_Z + HAUL_ABOVE
SECTION = 5.0
HEAD_DROP = 5.0
TOWER_HALF = 2.0
TOWER_HEIGHTS = tuple(range(15, 61, 5))
WHEEL_R = 2.0
WHEEL_FLANGE = 0.08          # the rim's flanges stand this far past the groove

CORNER_R = 0.35              # cabin corner radius (design D4)
WALL_LOW = 0.95
GLASS_TOP = 2.3
CEILING = 2.45
ROOF_TOP = 2.75
FLOOR_T = 0.35
DOOR_W = 1.8

# Tags (swatch, kind[, roof])
CONCRETE = lsk.CONCRETE
PLINTH = ("concrete", "plaster")
STEEL = ("detachable-steel", "metal")
FRAME = ("graphite", "metal")
CLAD = ("cladding", "metal")
CLAD_IN = ("cladding", "plain")
ROOF = ("slate", "metal", True)
ROOF_SLAB = ("slate", "metal")
GLASS = lsk.HUT_GLASS
GALV = lsk.GALV
GRATING = ("steel", "metal")
RED = ("signal-red", "metal")
WEIGHT = ("counterweight", "concrete")
TYRE = ("tyre", "plain")
ROPE = ("rubber", "plain")
RUBBER = lsk.RUBBER
MOTOR = ("motor-green", "metal")
EDGE = ("lift-yellow", "plain")
FLOOR = ("slate", "plain")
CABIN_IN = ("detachable-steel", "plain")   # cabin floor, inner walls and ceiling: cool dark grey behind the smoked glass
PLATFORM_TOP = ("stone", "concrete")
BOARD = ("steel", "metal")
LETTER = ("snow", "plain")
BINOCULAR = ("rental-blue", "metal")
BENCH = ("timber", "planks_h")

TYPES = {
    # cabin size: outside length x width (m) with rounded corners, doors per long side, carriage length, wheels per
    # track rope. Floor = L x W - (4 - pi) r^2 (spec 26-28 / 32-35 / 48-52 m²).
    "80": {"id": "lift.cablecar.80", "people": 80, "length": 7.2, "width": 3.8, "doors": 1, "carriage": 3.0, "wheels": 4},
    "100": {"id": "lift.cablecar.100", "people": 100, "length": 8.4, "width": 4.0, "doors": 1, "carriage": 3.4, "wheels": 4},
    "150": {"id": "lift.cablecar.150", "people": 150, "length": 12.2, "width": 4.0, "doors": 2, "carriage": 4.4, "wheels": 6},
}

BASE_LENGTH, BASE_WIDTH, BASE_AHEAD = 30.0, 18.0, 8.0
TOP_LENGTH, TOP_WIDTH, TOP_AHEAD = 24.0, 16.0, 6.0
ENTRANCE_BEHIND_BASE, EXIT_BEYOND_TOP = 10.0, 8.0     # LiftEnds
BULLWHEEL_BASE_Y = -11.5
HAUL_TURN_BASE_Y = -9.0
BULLWHEEL_TOP_Y = -5.0      # before mirroring (+5.0 in the exported frame)
HAUL_TURN_TOP_Y = -3.0


# --- helpers ------------------------------------------------------------------------------------------------------


def new_bm():
    bm = dk.new_bmesh()
    bm.faces.layers.int.get(COVER_LAYER) or bm.faces.layers.int.new(COVER_LAYER)   # before any face
    return bm


def cover(bm, faces):
    lay = bm.faces.layers.int[COVER_LAYER]
    for f in faces:
        f[lay] = 1


def _new_since(bm, n0):
    return dk._since(bm, n0)


def drop_snow(bm, n0):
    """Deletes the snow and ice faces added since `bm` had `n0` faces (parts that stand indoors)."""
    doomed = []
    for f in _new_since(bm, n0):
        t = dk.get_tag(bm, f)
        if t is not None and t[1] in ("snow", "ice"):
            doomed.append(f)
    if doomed:
        bmesh.ops.delete(bm, geom=doomed, context="FACES")


def move_since(bm, nv0, vec):
    bm.verts.ensure_lookup_table()
    bmesh.ops.translate(bm, verts=[bm.verts[i] for i in range(nv0, len(bm.verts))], vec=Vector(vec))


def turn_since(bm, nv0, centre, degrees):
    bm.verts.ensure_lookup_table()
    bmesh.ops.rotate(bm, verts=[bm.verts[i] for i in range(nv0, len(bm.verts))], cent=Vector(centre),
                     matrix=Matrix.Rotation(math.radians(degrees), 3, "Z"))


def plate(bm, pts, tag, out, gap=0.008):
    """A thin two-sided plate: the polygon facing `out` and its twin `gap` behind it facing back (4 tris a quad)."""
    out = Vector(out).normalized()
    f = dk._poly(bm, pts, tag, out)
    b = dk._poly(bm, [Vector(p) - out * gap for p in pts], tag, -out)
    return [f, b]


def angle(bm, p0, p1, d1, d2, w, tag):
    """An angle (L) profile from p0 to p1 whose two flanges, `w` wide, run along the unit directions d1 and d2 from the
    heel line p0-p1 (8 tris, open ends)."""
    p0, p1, d1, d2 = Vector(p0), Vector(p1), Vector(d1).normalized(), Vector(d2).normalized()
    faces = []
    for d, other in ((d1, d2), (d2, d1)):
        faces += plate(bm, [p0, p1, p1 + d * w, p0 + d * w], tag, -other)
    return faces


def tube(bm, p0, p1, r, tag, sides=6, caps=False):
    return dk.tube(bm, [p0, p1], r, tag, sides=sides, caps=caps)


def rope(bm, pts, lod, r=0.03):
    if lod == 0:
        dk.tube(bm, pts, r, ROPE, sides=6, caps=False)


def gable_roof(bm, x0, x1, y0, y1, eave, pitch, over, seed, lod, gables=CLAD, thick=0.22, cap=True):
    """A pitched roof with its ridge along Y over x0..x1 x y0..y1 from the eave height: two slabs on the snow-collecting
    roof slot (dark standing-seam steel), a painted fascia on both eaves, the gable triangles, the Heavy cap with its
    drooping lip (dk.roof_cap) and icicles under both eaves. Returns the ridge height."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    half = (x1 - x0) / 2
    tn = math.tan(math.radians(pitch))
    ridge = eave + tn * half
    ya, yb = y0 - over, y1 + over
    for sgn in (-1, 1):
        xe = cx + sgn * (half + over)
        ze = eave - tn * over
        normal = Vector((sgn * math.sin(math.radians(pitch)), 0, math.cos(math.radians(pitch))))
        p0 = Vector((xe, cy, ze)) + normal * (thick / 2)
        p1 = Vector((cx, cy, ridge)) + normal * (thick / 2)
        dk.beam(bm, p0, p1, yb - ya, thick, ROOF, up=normal)
        dk.beam(bm, (xe, ya, ze - 0.03), (xe, yb, ze - 0.03), 0.05, 0.24, FRAME, c=0.01, lod=lod)
        if cap:
            dk.icicles(bm, (xe + sgn * 0.12, ya + 0.15, ze - 0.12), (xe + sgn * 0.12, yb - 0.15, ze - 0.12),
                       seed=seed + (sgn > 0), lod=lod)
    for y, out in ((y0, (0, -1, 0)), (y1, (0, 1, 0))):
        if gables:
            dk._poly(bm, [(x0, y, eave), (x1, y, eave), (cx, y, ridge)], gables, Vector(out))
            if lod == 0:
                for sgn in (-1, 1):   # barge boards
                    yo = y + out[1] * over
                    dk.beam(bm, (cx + sgn * (half + over), yo, eave - tn * over + thick),
                            (cx, yo, ridge + thick), 0.05, 0.2, FRAME)
    if cap:
        dk.roof_cap(bm, cx, cy, y1 - y0, x1 - x0, eave, along="y", pitch=pitch, over_side=over, over_gable=over,
                    thick=thick, stations=12, seed=seed, lod=lod)
    return ridge


def glazed_wall(bm, side, pos, a0, a1, z0, z1, windows, portals, lod, tag=CLAD, mullion=1.6, transom=2.4,
                seams_from=None, inner=False, open_bays=()):
    """A clad wall with real openings: `windows` (centre, width, sill, head) get recessed dark glass with mullions,
    transoms and a sill; `portals` (centre, width, top) are open from z0; `open_bays` (centre, width, sill, head) stay
    open (no glass). Above `seams_from` the cladding gets horizontal panel seams every 0.6 m. `inner` adds a plain
    face on the inside (one quad) for walls seen from inside the hall."""
    clipped = []
    for c, w, t in portals:        # a portal reaching past the wall's end is open to the end
        l, r = max(a0, c - w / 2), min(a1, c + w / 2)
        clipped.append(((l + r) / 2, r - l, t))
    portals = clipped
    openings = [tuple(w) for w in windows] + [(c, w, z0, t) for c, w, t in portals] + [tuple(o) for o in open_bays]
    dk.wall(bm, side, pos, a0, a1, z0, z1, openings, tag, reveal=0.2, reveal_tag=FRAME, lod=lod)
    out = dk.OUT[side]
    for c, w, b, t in windows:
        l, r = c - w / 2, c + w / 2
        p = lambda aa, zz, dd: dk.wall_point(side, pos, aa, zz, dd)
        dk._poly(bm, [p(l, b, -0.16), p(r, b, -0.16), p(r, t, -0.16), p(l, t, -0.16)], GLASS, out)
        dk.wbox(bm, side, pos, l - 0.06, r + 0.06, b - 0.08, b, -0.18, 0.06, FRAME, c=0.01, lod=lod)
        if lod == 0:
            n = max(1, round(w / mullion))
            for i in range(1, n):
                a = l + w * i / n
                dk.wbox(bm, side, pos, a - 0.05, a + 0.05, b, t, -0.16, -0.08, FRAME)
            m = max(1, round((t - b) / transom))
            for j in range(1, m):
                z = b + (t - b) * j / m
                dk.wbox(bm, side, pos, l, r, z - 0.05, z + 0.05, -0.16, -0.08, FRAME)
    for c, w, t in portals:
        if lod == 0:
            for a in (c - w / 2, c + w / 2):
                if a0 <= a - 0.12 and a + 0.12 <= a1:
                    dk.wbox(bm, side, pos, a - 0.12, a + 0.12, z0, t, 0.0, 0.08, FRAME, c=0.01)
            dk.wbox(bm, side, pos, max(a0, c - w / 2 - 0.12), min(a1, c + w / 2 + 0.12), t, t + 0.3, 0.0, 0.08, FRAME, c=0.01)
    if lod == 0 and seams_from is not None:
        n = int((z1 - seams_from) / 0.6)
        for j in range(1, n + 1):
            z = seams_from + 0.6 * j
            if z < z1 - 0.1:
                dk.wbox(bm, side, pos, a0, a1, z - 0.015, z + 0.015, 0.0, lsk.SEAM, tag)
    if inner:
        p = lambda aa, zz: dk.wall_point(side, pos, aa, zz, -0.22)
        dk._poly(bm, [p(a0, z0), p(a1, z0), p(a1, z1), p(a0, z1)], CLAD_IN, -out)


def frame_columns(bm, side, pos, a_list, z0, z1, lod):
    """Bevelled painted frame columns standing 25 cm proud of a wall, with splice bands (the steel frame)."""
    for a in a_list:
        p0 = dk.wall_point(side, pos, a, z0, 0.13)
        p1 = dk.wall_point(side, pos, a, z1, 0.13)
        lsk.frame_member(bm, p0, p1, 0.26, 0.26, FRAME, up=tuple(dk.OUT[side]), seams=2.4, lod=lod)


def pit_edges(spec):
    half = spec["width"] / 2 + 0.08
    return TRACK - half, TRACK + half, -(spec["length"] / 2 + 0.7)


def platforms(bm, spec, front, back, z0, half_x, lod):
    """The boarding platform at cabin floor height: the island between the tracks (cabins open on both sides) whose
    line-side end is a slab cantilevered on steel brackets over a recess in the concrete base, ending at the hall
    front, and the walkway behind the slots. Yellow edges along the slots."""
    inner, _, pit_back = pit_edges(spec)
    z1 = PLATFORM_Z
    cant = min(front - 1.0, 2.0)                  # the concrete stops here; the slab carries on to the front
    dk.gbox(bm, (-inner + 0.6, pit_back, z0), (inner - 0.6, cant, z1 - 0.25), CONCRETE, step=None if lod else 1.0,
            skip=("-z",))
    dk.gbox(bm, (-inner, pit_back, z1 - 0.25), (inner, front, z1), PLATFORM_TOP, step=None if lod else 1.0)
    dk.gbox(bm, (-half_x, back, z0), (half_x, pit_back, z1), PLATFORM_TOP, step=None if lod else 1.0, skip=("-z",))
    if lod > 0:
        dk.gbox(bm, (-inner, cant, z0), (inner, front, z1 - 0.25), CONCRETE, step=None, skip=("-z", "+z"))
        return
    # Steel brackets under the cantilever and the recess's back wall.
    for x in (-inner + 0.3, 0.0, inner - 0.3):
        for y in (cant + 0.8, (cant + front) / 2 + 0.4, front - 0.3):
            if y < front:
                lsk.frame_member(bm, (x, cant, z0 + 0.1), (x, y, z1 - 0.25), 0.16, 0.16, FRAME, up=(1, 0, 0), seams=0)
    for s in (-1, 1):
        dk.cbox(bm, (min(s * inner, s * (inner - 0.3)), pit_back, z1), (max(s * inner, s * (inner - 0.3)), front - 0.2, z1 + 0.01),
                EDGE, c=0.0)
        xa, xb = s * (TRACK - spec["width"] / 2 - 0.08), s * min(half_x, TRACK + spec["width"] / 2 + 0.08)
        dk.cbox(bm, (min(xa, xb), pit_back - 0.3, z1), (max(xa, xb), pit_back, z1 + 0.01), EDGE, c=0.0)
        lsk.railing(bm, (s * (inner - 0.15), front - 0.15, z1), (s * 0.4, front - 0.15, z1), height=1.0, snow=False,
                    lod=lod)


def saddle_rails(bm, y0, y1, roof_z, lod):
    """The track ropes' saddle rails through the station, level at SADDLE_Z (their top) from the stop point back, hung
    from the roof beside the ropes. Returns the rope points at the stop (y = 0): the line's station support."""
    pts = {}
    for s in (-1, 1):
        c = s * TRACK
        side = "L" if s < 0 else "R"
        for k, xr in enumerate((c - ROPE_HALF, c + ROPE_HALF)):
            pts[f"Saddle_{side}{k + 1}"] = (xr, 0.0, SADDLE_Z)
            dk.cbox(bm, (xr - 0.1, y0, SADDLE_Z - 0.25), (xr + 0.1, y1, SADDLE_Z), GALV, c=0.015, lod=lod)
            if lod == 0:
                xh = xr + (0.38 if xr > c else -0.38)
                for y in (y0 + 0.3, (y0 + y1) / 2, y1 - 0.3):
                    lsk.frame_member(bm, (xh, y, SADDLE_Z - 0.25), (xh, y, roof_z), 0.12, 0.12, FRAME, seams=0)
                    dk.cbox(bm, (min(xh, xr) - 0.05, y - 0.08, SADDLE_Z - 0.35), (max(xh, xr) + 0.05, y + 0.08, SADDLE_Z - 0.25),
                            FRAME, c=0.01)
        pts[f"Haul_{side}"] = (c, 0.0, HAUL_Z)
    return pts


def sheave(bm, centre, axis, r, width, segs, tag=GALV):
    """A grooved rope sheave (lathe)."""
    w = width / 2
    prof = [(0.0, -w), (r + 0.06, -w), (r + 0.06, -w * 0.4), (r, 0.0), (r + 0.06, w * 0.4), (r + 0.06, w), (0.0, w)]
    return lsk.lathe(bm, centre, axis, prof, segs, tag)


def station_ropes(bm, track_end, haul_turn, wheel_y, lod):
    """The ropes inside the station: track ropes from the stop back to their end (counterweight sheave or anchorage),
    the haul rope back to a deflection sheave and in to the bullwheel. The view draws the line from the stop out."""
    if lod > 0:
        return
    for s in (-1, 1):
        c = s * TRACK
        for xr in (c - ROPE_HALF, c + ROPE_HALF):
            rope(bm, [(xr, 0.0, SADDLE_Z + 0.03), (xr, track_end, SADDLE_Z + 0.03)], lod)
        rope(bm, [(c, 0.0, HAUL_Z), (c, haul_turn, HAUL_Z), (s * WHEEL_R, wheel_y, HAUL_Z)], lod, r=0.025)
        sheave(bm, (c, haul_turn, HAUL_Z), "z", 0.5, 0.24, 12)
        lsk.frame_member(bm, (c, haul_turn, HAUL_Z + 0.12), (c, haul_turn, HAUL_Z + 1.6), 0.16, 0.16, FRAME, seams=0)


def name_board(bm, x, y, z, facing, lod):
    """The station's name board: a steel board with a red band and white lettering bars, facing -Y or +Y."""
    d = 1 if facing > 0 else -1
    dk.cbox(bm, (x - 3.6, min(y, y + d * 0.12), z), (x + 3.6, max(y, y + d * 0.12), z + 1.4), BOARD, c=0.02, lod=lod)
    y1 = y + d * 0.12
    dk.cbox(bm, (x - 3.3, min(y1, y1 + d * 0.05), z + 0.2), (x + 3.3, max(y1, y1 + d * 0.05), z + 1.2), RED, c=0.0)
    if lod == 0:
        y2 = y1 + d * 0.05
        for i in range(5):
            xx = x - 2.4 + i * 1.2
            dk.cbox(bm, (xx - 0.35, min(y2, y2 + d * 0.03), z + 0.45), (xx + 0.35, max(y2, y2 + d * 0.03), z + 0.95), LETTER, c=0.0)
        dk.snow_roll(bm, (x - 3.6, y + d * 0.06, z + 1.4), (x + 3.6, y + d * 0.06, z + 1.4), width=0.14, height=0.12, lod=lod)


def control_cabin(bm, x0, x1, y0, y1, z0, door_side, glazed, seed, lod):
    """The detachable kit's glazed operator cabin as the control cabin at the platform, raised to `z0`; indoors, so its
    Heavy cap is dropped."""
    n0, nv0 = len(bm.faces), len(bm.verts)
    dtk._cabin(bm, x0, x1, y0, y1, door_side, glazed, seed, lod)
    move_since(bm, nv0, (0, 0, z0))
    drop_snow(bm, n0)


# --- base station ----------------------------------------------------------------------------------------------


def base_station(kind, lod=0):
    """Concrete base with plinth and steps; the boarding hall (steel frame, clad walls with panel seams, recessed
    window front with mullions and transoms, open portals for the cabins) over the island platform with its
    cantilevered line-side slab; saddle rails; the name board on the front gable; the drive room behind with the 4 m
    bullwheel, gearbox and motor on its open machinery deck; a counterweight shaft per track at the back with the
    weights and the deflection sheaves seen through slots; the entrance between the shafts under a canopy with maze
    barriers, the lift sign and a ramp up the passage to the platform; the glazed control cabin on the island."""
    spec = TYPES[kind]
    bm, sign, pts = new_bm(), new_bm(), {}
    X = BASE_WIDTH / 2 - 0.5                  # walls (8.5); roofs overhang 0.2
    F = BASE_AHEAD - 0.4                      # hall front wall (7.6)
    B = -8.0                                  # hall back wall
    back = BASE_AHEAD - BASE_LENGTH           # footprint back (-22)
    z0 = 0.3                                  # top of the concrete base
    eave = 11.0
    # The slab is sunk 0.3 m into the ground (uneven terrain, CableCarModelTests); the steps rise from the ground.
    lsk.concrete_base(bm, (-X, back + 0.4, -0.3), (X, F, z0), plinth=0.1, plinth_h=0.45, lod=lod)
    lsk.flight(bm, "front", (-X, back + 0.4, X, F), 0.0, 3.2, 0.0, z0, lod=lod)
    platforms(bm, spec, F - 0.3, B + 0.3, z0, X - 0.3, lod)

    # Hall: side walls with five window bays over a concrete plinth band, frame columns between the bays.
    bays = 5
    bw = (F - B) / bays
    cols = [B + bw * i for i in range(bays + 1)]
    wins = [(B + bw * (i + 0.5), bw - 0.55, 2.2, eave - 1.6) for i in range(bays)]
    for side, pos in (("left", -X), ("right", X)):
        glazed_wall(bm, side, pos, B, F, z0, eave, wins, [], lod, seams_from=eave - 1.6, inner=True)
        dk.wbox(bm, side, pos, B, F, z0, 1.4, 0.0, 0.08, PLINTH, c=0.015, lod=lod)
        frame_columns(bm, side, pos, cols[1:-1], z0, eave, lod)
    for x in (-X, X):
        for y in (B, F):
            lsk.frame_member(bm, (x, y, z0), (x, y, eave), 0.34, 0.34, FRAME, seams=2.4, lod=lod)
    # Front (line side): portals for the cabins, the window front between them.
    glazed_wall(bm, "back", F, -X, X, z0, eave, [(0.0, 6.0, 1.9, eave - 1.6)], [(-TRACK, 4.8, 10.0), (TRACK, 4.8, 10.0)],
                lod, seams_from=10.3)
    # Back wall with the doorway from the entrance passage (two-sided: the drive deck looks at it).
    dk.gbox(bm, (-X, B, z0), (-1.6, B + 0.3, eave), CLAD, step=None if lod else 1.5)
    dk.gbox(bm, (1.6, B, z0), (X, B + 0.3, eave), CLAD, step=None if lod else 1.5)
    dk.gbox(bm, (-1.6, B, PLATFORM_Z + 2.4), (1.6, B + 0.3, eave), CLAD, step=None if lod else 1.5)
    gable_roof(bm, -X, X, B, F, eave, 15.0, 0.12, seed=11, lod=lod)       # the Heavy lip stays inside x +-9
    name_board(bm, 0.0, F, eave + 0.3, +1, lod)
    pts.update(saddle_rails(bm, -6.5, 0.4, eave, lod))
    for s in (-1, 1):
        pts[f"Stop_{'L' if s < 0 else 'R'}"] = (s * TRACK, 0.0, PLATFORM_Z)
    control_cabin(bm, -1.5, 1.5, -5.4, -3.0, PLATFORM_Z, "front", ("back", "left", "right"), 31, lod)

    # Drive room: closed concrete ground floor either side of the entrance passage, open machinery deck under a gable
    # roof on steel columns, railings round the deck edge.
    d0, d1 = -15.0, B
    deck = 6.0
    for x0, x1 in ((-X, -2.0), (2.0, X)):
        dk.gbox(bm, (x0, d0, z0), (x1, d1, deck), CONCRETE, step=None if lod else 1.5)
    dk.gbox(bm, (-2.0, d0, deck - 0.5), (2.0, d1, deck), CONCRETE, step=None if lod else 1.5)
    droof = 11.4
    for x, y in ((-X + 0.2, d0 + 0.2), (X - 0.2, d0 + 0.2), (-X + 0.2, d1 - 0.2), (X - 0.2, d1 - 0.2)):
        lsk.frame_member(bm, (x, y, deck), (x, y, droof), 0.34, 0.34, FRAME, seams=0, lod=lod)
    dk.cbox(bm, (-X - 0.05, d0, droof - 0.6), (X + 0.05, d1, droof), CLAD, c=0.02, lod=lod)
    gable_roof(bm, -X, X, d0, d1, droof, 15.0, 0.12, seed=12, lod=lod, gables=CLAD)
    pts["Bullwheel"] = (0.0, BULLWHEEL_BASE_Y, HAUL_Z)
    if lod == 0:
        for p0, p1 in (((-X + 0.15, d1 - 0.4, deck), (-X + 0.15, d0 + 0.4, deck)), ((X - 0.15, d0 + 0.4, deck), (X - 0.15, d1 - 0.4, deck)),
                       ((-X + 0.4, d0 + 0.15, deck), (X - 0.4, d0 + 0.15, deck))):
            lsk.railing(bm, p0, p1, height=1.1, lod=lod)
        # Gearbox and motor under the wheel hub, the drive shaft up to the hub.
        lsk.housing(bm, (-1.0, BULLWHEEL_BASE_Y - 1.0, deck), (1.0, BULLWHEEL_BASE_Y + 1.0, deck + 1.2), MOTOR, lod=lod)
        lsk.lathe(bm, (0, BULLWHEEL_BASE_Y, 0), "z", [(0, deck + 1.2), (0.25, deck + 1.2), (0.25, HAUL_Z - 0.3), (0, HAUL_Z - 0.3)],
                  10, STEEL)
        lsk.lathe(bm, (1.0, BULLWHEEL_BASE_Y, deck + 0.6), "x", [(0, 0.0), (0.55, 0.0), (0.6, 0.15), (0.6, 2.2), (0.55, 2.4), (0, 2.4)],
                  12, MOTOR)
        dk.cbox(bm, (3.4, BULLWHEEL_BASE_Y - 0.5, deck), (3.9, BULLWHEEL_BASE_Y + 0.5, deck + 1.1), MOTOR, c=0.02)
        dk.cbox(bm, (-2.2, BULLWHEEL_BASE_Y - 1.3, deck), (4.2, BULLWHEEL_BASE_Y + 1.3, deck + 0.12), STEEL, c=0.01)
    else:
        dk.cbox(bm, (-1.0, BULLWHEEL_BASE_Y - 1.0, deck), (1.0, BULLWHEEL_BASE_Y + 1.0, HAUL_Z - 0.3), MOTOR, lod=lod)

    # Counterweight shafts at the back, one per track: the ropes over a sheave and down to two weight blocks, seen
    # through slots in the outer and back faces.
    s0, s1 = back + 0.4, d0
    top = 15.0
    sheave_y = s1 - 1.2
    step = None if lod else 2.0
    for s in (-1, 1):
        c = s * TRACK
        xi, xo = s * 3.6, s * X
        lo_x, hi_x = min(xi, xo), max(xi, xo)
        slot0, slot1 = 1.6, 12.6
        dk.gbox(bm, (min(xi, xi + s * 0.4), s0, z0), (max(xi, xi + s * 0.4), s1, top), CONCRETE, step=step)
        dk.gbox(bm, (lo_x, s1 - 0.4, z0), (hi_x, s1, top), CONCRETE, step=step)
        xw0, xw1 = min(xo - s * 0.4, xo), max(xo - s * 0.4, xo)
        if lod > 0:
            dk.gbox(bm, (lo_x, s0, z0), (hi_x, s1 - 0.4, top), CONCRETE, step=None)
        else:
            dk.gbox(bm, (xw0, s0, z0), (xw1, s0 + 0.9, top), CONCRETE, step=step)
            dk.gbox(bm, (xw0, s1 - 1.3, z0), (xw1, s1 - 0.4, top), CONCRETE, step=step)
            dk.gbox(bm, (xw0, s0 + 0.9, z0), (xw1, s1 - 1.3, slot0), CONCRETE, step=step)
            dk.gbox(bm, (xw0, s0 + 0.9, slot1), (xw1, s1 - 1.3, top), CONCRETE, step=step)
            dk.gbox(bm, (lo_x, s0, z0), (c - 0.8, s0 + 0.4, top), CONCRETE, step=step)
            dk.gbox(bm, (c + 0.8, s0, z0), (hi_x, s0 + 0.4, top), CONCRETE, step=step)
            dk.gbox(bm, (c - 0.8, s0, z0), (c + 0.8, s0 + 0.4, slot0), CONCRETE, step=step)
            dk.gbox(bm, (c - 0.8, s0, slot1), (c + 0.8, s0 + 0.4, top), CONCRETE, step=step)
            for x0, x1 in ((c - 1.25, c - 0.08), (c + 0.08, c + 1.25)):
                dk.cbox(bm, (x0, s0 + 0.6, 1.8), (x1, s1 - 2.4, 4.4), WEIGHT, c=0.03)
                for zz in (2.65, 3.55):      # the stacked plates' joints
                    dk.cbox(bm, (x0 - 0.01, s0 + 0.59, zz - 0.02), (x1 + 0.01, s1 - 2.39, zz + 0.02), WEIGHT, c=0.0)
            dk.cbox(bm, (c - 1.3, s0 + 0.8, 4.4), (c + 1.3, s1 - 2.6, 4.7), STEEL, c=0.02)
            sheave(bm, (c, sheave_y, SADDLE_Z - 1.0), "x", 1.0, 1.6, 16)
            for xr in (c - ROPE_HALF, c + ROPE_HALF):
                rope(bm, [(xr, sheave_y - 1.0, SADDLE_Z - 1.0), (xr, sheave_y - 1.0, 4.7)], lod)
            # grating gallery and railing at the slot
            dk.cbox(bm, (xw0 - s * 0.0, s0 + 0.9, slot1), (xw1, s1 - 1.3, slot1 + 0.08), GRATING, c=0.0)
        gable_roof(bm, lo_x, hi_x, s0, s1, top, 25.0, 0.12, seed=13 + s, lod=lod, gables=CONCRETE)
    station_ropes(bm, sheave_y, HAUL_TURN_BASE_Y, BULLWHEEL_BASE_Y, lod)

    # Entrance between the shafts: canopy on posts, maze barriers, the lift sign, a ramp up the passage.
    gable_roof(bm, -3.2, 3.2, s0, s1, 3.6, 20.0, 0.0, seed=17, lod=lod, gables=None, thick=0.16)
    for x in (-3.0, 3.0):
        lsk.frame_member(bm, (x, s0 + 0.3, z0), (x, s0 + 0.3, 3.6), 0.2, 0.2, FRAME, seams=0, lod=lod)
    nv0 = len(bm.verts)
    lsk.maze(bm, -2.8, 2.8, s0 + 0.3, 3, lod=lod)
    move_since(bm, nv0, (0, 0, z0))          # on the concrete base
    lsk.ramp(bm, (0.0, s0 + 3.4), (0.0, B - 0.1), 3.0, z0, PLATFORM_Z, rails=("left", "right"), lod=lod)
    lsk.lift_sign(bm, sign, 2.2, back + 0.2, lod=lod)
    pts["Entrance"] = (0.0, back - ENTRANCE_BEHIND_BASE, 0.0)
    lsk.unlit(bm)
    return bm, pts, sign


# --- top station -----------------------------------------------------------------------------------------------


def anchorage(bm, c, drum_y, lod):
    """The track rope anchorage of one track (design D2): a concrete bollard drum per rope (2.5 m across, axis across
    the line) on bearing blocks, each rope wound three turns round its drum from the saddle rail."""
    r = 1.25
    zc = SADDLE_Z + 0.03 - r - 0.03
    for k, xr in enumerate((c - ROPE_HALF, c + ROPE_HALF)):
        xa, xb = (c - 1.25, c - 0.05) if k == 0 else (c + 0.05, c + 1.25)
        xm = (xa + xb) / 2
        w = (xb - xa) / 2
        prof = [(0.0, -w), (r + 0.12, -w), (r + 0.12, -w + 0.08), (r, -w + 0.08), (r, w - 0.08), (r + 0.12, w - 0.08),
                (r + 0.12, w), (0.0, w)]
        lsk.lathe(bm, (xm, drum_y, zc), "x", prof, 16 if lod == 0 else 8, CONCRETE)
        if lod == 0:
            # three turns of rope round the drum, coming in at the top towards +Y (the line side) and tied back
            n, turns = 14, 3
            path = [(xr, -0.0 + drum_y + 3.0, SADDLE_Z + 0.03)]
            for i in range(turns * n + 1):
                a = math.pi / 2 + 2 * math.pi * i / n
                x = xr - 0.3 + 0.6 * i / (turns * n)
                path.append((x, drum_y + (r + 0.03) * math.cos(a), zc + (r + 0.03) * math.sin(a)))
            dk.tube(bm, path, 0.03, ROPE, sides=6, caps=False)
    for x in (c - 1.45, c + 1.45):
        dk.gbox(bm, (x - 0.2, drum_y - 1.0, PLATFORM_Z), (x + 0.2, drum_y + 1.0, zc + 0.4), CONCRETE, step=None)
    if lod == 0:    # the axle through both drums
        lsk.lathe(bm, (c - 1.45, drum_y, zc), "x", [(0, -0.25), (0.25, -0.25), (0.25, 3.15), (0, 3.15)], 8, STEEL)


def top_station(kind, lod=0):
    """Top station on its concrete deck (Unity adds the plinth below): the island platform with its cantilevered
    line-side slab, saddle rails ending at the anchorage bay (a concrete bollard drum per track rope, the ropes wound
    three turns, open on the outer side), the 4 m return wheel, the hall's open cabin bays under glazed skirts, the
    flat roof as the viewing terrace (railings, binoculars, stair house), the control cabin on the island and the back
    terrace with the exit doors, benches, lift sign and the steps down to the deck bottom."""
    spec = TYPES[kind]
    bm, sign, pts = new_bm(), new_bm(), {}
    X = TOP_WIDTH / 2
    F = TOP_AHEAD                             # deck front (the line side)
    back = TOP_AHEAD - TOP_LENGTH             # deck back (-18)
    B = -12.0                                 # hall back wall; the terrace behind it
    deck = 0.3
    eave = 11.0
    lsk.concrete_base(bm, (-X, back, 0.0), (X, F, deck), plinth=0.0, lod=lod)
    platforms(bm, spec, F - 0.3, B + 0.3, deck, X - 0.3, lod)
    Xw = X - 0.4
    bay = -(spec["length"] / 2 + 0.8)
    skirt = PLATFORM_Z + ROOF_TOP + 0.6
    drum_y = -9.5
    for side, pos in (("left", -Xw), ("right", Xw)):
        # cabin bay: open below the glazed skirt
        glazed_wall(bm, side, pos, bay, F, skirt, eave, [(((bay + F) / 2), (F - bay) - 0.8, skirt + 0.6, eave - 1.6)], [],
                    lod, seams_from=eave - 1.6, inner=True)
        dk.wbox(bm, side, pos, bay, F, skirt - 0.25, skirt, 0.0, 0.1, FRAME, c=0.01, lod=lod)
        # behind the bay: closed with windows, the anchorage bay open on the outer side
        glazed_wall(bm, side, pos, B, bay, deck, eave, [], [], lod, seams_from=eave - 1.6, inner=False,
                    open_bays=[(drum_y, 3.6, PLATFORM_Z + 1.2, eave - 2.0)] if B < drum_y - 1.8 and drum_y + 1.8 < bay else [])
        frame_columns(bm, side, pos, [bay], deck, eave, lod)
    for x in (-Xw, Xw):
        for y in (B, F - 0.2):
            lsk.frame_member(bm, (x, y, deck), (x, y, eave), 0.3, 0.3, FRAME, seams=2.4, lod=lod)
    glazed_wall(bm, "back", F - 0.2, -Xw, Xw, deck, eave, [(0.0, 6.0, 1.9, eave - 1.6)],
                [(-TRACK, 4.8, 10.0), (TRACK, 4.8, 10.0)], lod, seams_from=10.3)
    # Back wall with the exit doors.
    glazed_wall(bm, "front", B, -Xw, Xw, deck, eave, [(-5.0, 2.4, 2.4, 9.0), (5.0, 2.4, 2.4, 9.0)], [], lod,
                seams_from=9.4, open_bays=[(0.0, 2.6, PLATFORM_Z, PLATFORM_Z + 2.4)])
    if lod == 0:
        for x in (-0.65, 0.65):
            dk.door(bm, "front", B, x, PLATFORM_Z, w=1.3, h=2.4, leaf=FRAME, frame=FRAME, handle=STEEL, glass=GLASS, lod=lod)
    else:
        dk._poly(bm, [(-1.3, B - 0.0, PLATFORM_Z), (1.3, B, PLATFORM_Z), (1.3, B, PLATFORM_Z + 2.4), (-1.3, B, PLATFORM_Z + 2.4)],
                 GLASS, Vector((0, -1, 0)))
    # Flat roof = the viewing terrace: slab, fascia, railings round it, binoculars, the stair house.
    # The slab and fascia stand 0.37 m in from the x +-8 footprint so the Heavy cap's drooping lip (0.31 m, up to
    # 0.36 m with its jitter) overhangs the fascia and still stays inside the footprint; icicles under the fascia.
    roof = eave + 0.4
    E = X - 0.37
    n0 = len(bm.faces)
    dk.gbox(bm, (-E, B, eave), (E, F, roof), ROOF_SLAB, step=None)
    for f in _new_since(bm, n0):
        f.normal_update()
        if f.normal.z > 0.9:
            dk.set_tag(bm, f, ROOF)
    dk.cbox(bm, (-E, B - 0.05, eave - 0.3), (E, F, eave + 0.05), FRAME, c=0.02, lod=lod)
    ice = eave - 0.3
    for i, (p0, p1) in enumerate((((-E - 0.06, B + 0.1, ice), (-E - 0.06, F - 0.1, ice)),
                                  ((E + 0.06, B + 0.1, ice), (E + 0.06, F - 0.1, ice)),
                                  ((-E + 0.1, B - 0.11, ice), (E - 0.1, B - 0.11, ice)),
                                  ((-E + 0.1, F - 0.06, ice), (E - 0.1, F - 0.06, ice)))):
        dk.icicles(bm, p0, p1, seed=44 + i, lod=lod)
    sx0, sx1, sy0, sy1 = -X + 0.6, -X + 3.6, B + 0.6, B + 3.8      # its Heavy lip stays inside x +-8
    dk.gbox(bm, (sx0, sy0, roof), (sx1, sy1, roof + 2.6), CLAD, step=None if lod else 1.0, skip=("-z", "+z"))
    n0 = len(bm.faces)
    dk.cbox(bm, (sx0 - 0.15, sy0 - 0.15, roof + 2.6), (sx1 + 0.15, sy1 + 0.15, roof + 2.8), ROOF_SLAB, c=0.02, lod=lod)
    lsk.snow_tops(bm, n0)
    dtk._flat_cap(bm, (sx0 + sx1) / 2, (sx1 - sx0) / 2 + 0.15, sy0 - 0.15, sy1 + 0.15, roof + 2.8, 41, lod)
    if lod > 0:
        dtk._flat_cap(bm, 0.0, E, B, F, roof, 42, lod)
    else:
        dk.door(bm, "right", sx1, (sy0 + sy1) / 2, roof, w=1.0, h=2.1, leaf=FRAME, frame=FRAME, handle=STEEL, glass=GLASS)
        r0 = roof
        for p0, p1 in (((sx1 + 0.2, B + 0.25, r0), (E - 0.25, B + 0.25, r0)), ((E - 0.25, B + 0.25, r0), (E - 0.25, F - 0.25, r0)),
                       ((E - 0.25, F - 0.25, r0), (-E + 0.25, F - 0.25, r0)), ((-E + 0.25, F - 0.25, r0), (-E + 0.25, sy1 + 0.2, r0))):
            lsk.railing(bm, p0, p1, height=1.1, lod=lod)
        for x in (-4.5, 4.5):
            lsk.frame_member(bm, (x, F - 1.2, roof), (x, F - 1.2, roof + 1.1), 0.1, 0.1, STEEL, seams=0)
            dk.cbox(bm, (x - 0.25, F - 1.4, roof + 1.1), (x + 0.25, F - 0.9, roof + 1.4), BINOCULAR, c=0.03)
        # terrace snow: the flat cap over the whole roof slab, its lip over the fascia (Heavy)
        dtk._flat_cap(bm, 0.0, E, B, F, roof, 42, lod)
    name_board(bm, 0.0, F - 0.2, eave - 1.45, +1, lod)
    pts.update(saddle_rails(bm, -6.8, 0.4, eave, lod))
    for s in (-1, 1):
        pts[f"Stop_{'L' if s < 0 else 'R'}"] = (s * TRACK, 0.0, PLATFORM_Z)
    control_cabin(bm, -1.5, 1.5, -5.6, -3.2, PLATFORM_Z, "front", ("back", "left", "right"), 43, lod)

    # Track rope anchorage: per track a pair of bollard drums the ropes are wound round, behind the slot.
    for s in (-1, 1):
        anchorage(bm, s * TRACK, drum_y, lod)
    pts["Bullwheel"] = (0.0, BULLWHEEL_TOP_Y, HAUL_Z)
    lsk.frame_member(bm, (0.0, BULLWHEEL_TOP_Y, HAUL_Z + 0.3), (0.0, BULLWHEEL_TOP_Y, eave), 0.5, 0.5, FRAME, seams=0, lod=lod)
    if lod == 0:
        lsk.housing(bm, (-0.8, BULLWHEEL_TOP_Y - 0.8, eave - 1.6), (0.8, BULLWHEEL_TOP_Y + 0.8, eave - 0.6), FRAME, lod=lod)
    station_ropes(bm, drum_y + 3.0, HAUL_TURN_TOP_Y, BULLWHEEL_TOP_Y, lod)

    # Back terrace at platform level behind the hall, with railings, benches and the exit steps to the deck bottom.
    dk.gbox(bm, (-X, back + 1.6, deck), (X, B, PLATFORM_Z), lsk.DECK, step=None if lod else 1.0, skip=("-z",))
    n0 = len(bm.faces)
    for i in range(4):
        y1 = back + 1.6 - 0.4 * i
        dk.cbox(bm, (-1.6, y1 - 0.4, 0.0), (1.6, y1, PLATFORM_Z - 0.25 * i), CONCRETE, c=0.01, lod=lod)
    lsk.snow_tops(bm, n0)
    if lod == 0:
        for p0, p1 in (((-1.8, back + 1.7, PLATFORM_Z), (-X + 0.15, back + 1.7, PLATFORM_Z)),
                       ((-X + 0.15, back + 1.7, PLATFORM_Z), (-X + 0.15, B - 0.2, PLATFORM_Z)),
                       ((1.8, back + 1.7, PLATFORM_Z), (X - 0.15, back + 1.7, PLATFORM_Z)),
                       ((X - 0.15, back + 1.7, PLATFORM_Z), (X - 0.15, B - 0.2, PLATFORM_Z))):
            lsk.railing(bm, p0, p1, lod=lod)
        for x in (-5.0, 5.0):  # benches
            dk.cbox(bm, (x - 0.9, back + 2.2, PLATFORM_Z + 0.4), (x + 0.9, back + 2.6, PLATFORM_Z + 0.48), BENCH, c=0.01)
            for xx in (x - 0.7, x + 0.7):
                dk.cbox(bm, (xx - 0.05, back + 2.3, PLATFORM_Z), (xx + 0.05, back + 2.5, PLATFORM_Z + 0.4), STEEL, c=0.0)
    pts["Exit"] = (0.0, back - EXIT_BEYOND_TOP, 0.0)
    for i, (x, y) in enumerate(((-X, back), (X, back), (X, F), (-X, F))):
        pts[f"Plinth_{i + 1}"] = (x, y, 0.0)
    lsk.unlit(bm)
    pts = mirror_y(bm, pts)
    # The lift sign after the mirror (a mirrored sign would read backwards): beside the exit steps, facing the exit.
    nb, ns = len(bm.verts), len(sign.verts)
    lsk.lift_sign(bm, sign, 0.0, 0.0, lod=lod)
    for target, n in ((bm, nb), (sign, ns)):
        turn_since(target, n, (0, 0, 0), 180.0)
        move_since(target, n, (-2.6, -back - 0.3, deck))
    return bm, pts, sign


def mirror_y(bm, points):
    """Mirrors a part in Y (y -> -y) keeping outward normals; points too."""
    for v in bm.verts:
        v.co.y = -v.co.y
    bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    return {k: (x, -y, z) for k, (x, y, z) in points.items()}


# --- bullwheel -------------------------------------------------------------------------------------------------


def bullwheel(lod=0):
    """Horizontal haul rope wheel (pivot = wheel centre): the grooved rim (groove radius WHEEL_R, flanges
    WHEEL_FLANGE past it), six spokes and the hub; the view spins it."""
    bm = new_bm()
    r, f = WHEEL_R, WHEEL_FLANGE
    if lod == 0:
        prof = [(r - 0.22, -0.14), (r + f, -0.14), (r + f, -0.06), (r, -0.02), (r, 0.02), (r + f, 0.06), (r + f, 0.14),
                (r - 0.22, 0.14)]
        lsk.lathe(bm, (0, 0, 0), "z", prof, 32, GALV)
        for i in range(6):
            a = math.pi * i / 3
            p = Vector(((r - 0.22) * math.cos(a), (r - 0.22) * math.sin(a), 0.0))
            q = Vector((0.55 * math.cos(a), 0.55 * math.sin(a), 0.0))
            lsk.frame_member(bm, q, p, 0.16, 0.22, STEEL, seams=0)
        lsk.lathe(bm, (0, 0, 0), "z", [(0.0, -0.4), (0.6, -0.4), (0.6, -0.15), (0.45, 0.0), (0.6, 0.15), (0.6, 0.4), (0.0, 0.4)],
                  16, STEEL)
    else:
        lsk.lathe(bm, (0, 0, 0), "z", [(r - 0.22, -0.14), (r + f, -0.14), (r + f, 0.14), (r - 0.22, 0.14)], 8, GALV)
        for i in range(2):
            a = math.pi * i / 2
            p = Vector(((r - 0.22) * math.cos(a), (r - 0.22) * math.sin(a), 0.0))
            dk.beam(bm, p, -p, 0.2, 0.24, STEEL)
    return bm, {}, None


# --- towers ----------------------------------------------------------------------------------------------------


CORNERS = ((1, 1), (-1, 1), (-1, -1), (1, -1))


def _lattice(bm, z0, z1, lod, half=TOWER_HALF, ladder=True, braces=True):
    """A square lattice shaft from z0 to z1 of angle profiles: corner legs, a horizontal angle at the bottom of every
    face, X bracing with gusset plates at the nodes and the service ladder inside (rails and rungs every 30 cm).
    LOD1: square legs and one flat diagonal per face."""
    if lod > 0:
        for sx, sy in CORNERS:
            dk.beam(bm, (sx * half, sy * half, z0), (sx * half, sy * half, z1), 0.28, 0.28, STEEL)
        for (ax, ay), (bx, by) in zip(CORNERS, CORNERS[1:] + CORNERS[:1]):
            out = Vector((ax + bx, ay + by, 0)).normalized()
            pa, pb = Vector((ax * half, ay * half, z0)), Vector((bx * half, by * half, z1))
            d = Vector((0, 0, 0.18))
            plate(bm, [pa, pb, pb + d, pa + d], STEEL, out, gap=0.02)
        return
    w = 0.22
    for sx, sy in CORNERS:
        angle(bm, (sx * half, sy * half, z0), (sx * half, sy * half, z1), (-sx, 0, 0), (0, -sy, 0), w, STEEL)
    for (ax, ay), (bx, by) in zip(CORNERS, CORNERS[1:] + CORNERS[:1]):
        out = Vector((ax + bx, ay + by, 0)).normalized()
        pa = Vector((ax * half, ay * half, 0.0))
        pb = Vector((bx * half, by * half, 0.0))
        along = (pb - pa).normalized()
        zb = z0 + 0.12
        angle(bm, pa + Vector((0, 0, zb)), pb + Vector((0, 0, zb)), (0, 0, 1), -out, 0.14, STEEL)
        if braces:
            for p, q in ((pa, pb), (pb, pa)):
                a0, a1 = p + Vector((0, 0, zb)), q + Vector((0, 0, z1 - 0.1))
                angle(bm, a0, a1, _perp(a1 - a0, out), -out, 0.1, STEEL)
            # gusset plates at the four nodes of the face
            for corner, toward in ((pa, pb), (pb, pa)):
                for zc, dz in ((zb, 1), (z1 - 0.1, -1)):
                    c = corner + Vector((0, 0, zc))
                    plate(bm, [c, c + (toward - corner).normalized() * 0.45, c + Vector((0, 0, dz * 0.45))], STEEL, out,
                          gap=0.012)
    if ladder:
        y = -half + 0.45
        for x in (-0.2, 0.2):
            dk.beam(bm, (x, y, z0), (x, y, z1), 0.05, 0.05, GALV)
        z = z0 + 0.15
        while z < z1 - 0.01:
            for out in ((0, -1, 0), (0, 1, 0)):
                dk._poly(bm, [(-0.2, y + out[1] * 0.012, z - 0.012), (0.2, y + out[1] * 0.012, z - 0.012),
                              (0.2, y + out[1] * 0.012, z + 0.012), (-0.2, y + out[1] * 0.012, z + 0.012)], GALV, Vector(out))
            z += 0.3


def _perp(d, out):
    """In the face plane (normal `out`), the unit vector perpendicular to the direction d."""
    d = Vector(d).normalized()
    return Vector(out).cross(d).normalized()


def tower_foot(lod=0):
    """Four concrete footings under the legs with bolted steel base plates (standing on the ground at the tower axis)."""
    bm = new_bm()
    if lod > 0:
        dk.gbox(bm, (-TOWER_HALF - 0.7, -TOWER_HALF - 0.7, -0.5), (TOWER_HALF + 0.7, TOWER_HALF + 0.7, 0.4), CONCRETE, step=None)
        return bm, {}, None
    for sx, sy in CORNERS:
        x, y = sx * TOWER_HALF, sy * TOWER_HALF
        dk.cbox(bm, (x - 0.7, y - 0.7, -0.5), (x + 0.7, y + 0.7, 0.4), CONCRETE, c=0.04)
        dk.gbox(bm, (x - 0.32, y - 0.32, 0.4), (x + 0.32, y + 0.32, 0.44), STEEL, step=None, skip=("-z",))
        for bx, by in ((-1, -1), (1, 1)):
            dk.gbox(bm, (x + bx * 0.22 - 0.03, y + by * 0.22 - 0.03, 0.44), (x + bx * 0.22 + 0.03, y + by * 0.22 + 0.03, 0.5),
                    GALV, step=None, skip=("-z",))
    return bm, {}, None


def tower_section(lod=0):
    """One 5 m lattice section with its ladder (stacked from the ground up, never scaled)."""
    bm = new_bm()
    _lattice(bm, 0.0, SECTION, lod)
    return bm, {}, None


def _shoe(bm, xr, lod):
    """A curved saddle shoe under one track rope: level over the tower, curving down at both ends; top at z = 0 at
    y = 0 (the saddle point)."""
    n = 9 if lod == 0 else 3
    rings = []
    for i in range(n):
        y = -1.8 + 3.6 * i / (n - 1)
        t = max(0.0, (abs(y) - 0.6) / 1.2)
        zt = -0.14 * t * t
        rings.append([(xr - 0.12, y, zt - 0.22), (xr + 0.12, y, zt - 0.22), (xr + 0.12, y, zt), (xr - 0.12, y, zt)])
    dk.loft(bm, rings, GALV)


def _roller(bm, x, y, z, lod):
    lsk.lathe(bm, (x, y, z), "x", [(0.0, -0.08), (0.12, -0.08), (0.12, 0.08), (0.0, 0.08)], 8 if lod == 0 else 4, TYRE)


def tower_head(lod=0):
    """The top 5 m of lattice (with the ladder), the shaft continued above the saddle line to a bevelled box-girder
    crossarm across both tracks with knee braces, the grated head platform with its railing on the crossarm, and per
    track two hanger posts carrying a curved saddle shoe under each track rope (top at z = 0) and a haul-rope roller
    set under the haul rope. Pivot = the saddle line on the tower axis."""
    bm, pts = new_bm(), {}
    gantry = 2.2
    _lattice(bm, -HEAD_DROP, 0.0, lod)
    _lattice(bm, 0.0, gantry, lod, ladder=False, braces=lod == 0)
    span = TRACK + 1.6
    lsk.frame_member(bm, (-span, 0.0, gantry + 0.28), (span, 0.0, gantry + 0.28), 0.9, 0.56, FRAME, seams=0, lod=lod)
    if lod == 0:
        for s in (-1, 1):
            dk.beam(bm, (s * TOWER_HALF, 0.0, -1.5), (s * (TRACK - 1.8), 0.0, gantry), 0.2, 0.2, FRAME)
        # grated platform on the crossarm's back side, with a railing along its outer edge and the ends
        dk.cbox(bm, (-span, -1.3, gantry + 0.56), (span, -0.45, gantry + 0.62), GRATING, c=0.0)
        yr = -1.25
        n = 6
        for i in range(n + 1):
            x = -span + 0.05 + (2 * span - 0.1) * i / n
            dk.beam(bm, (x, yr, gantry + 0.62), (x, yr, gantry + 1.72), 0.05, 0.05, FRAME)
        for h in (1.1, 0.55):
            dk.beam(bm, (-span + 0.05, yr, gantry + 0.62 + h), (span - 0.05, yr, gantry + 0.62 + h), 0.05, 0.05, FRAME)
    for s in (-1, 1):
        c = s * TRACK
        for xp, xr in ((c - 1.0, c - ROPE_HALF), (c + 1.0, c + ROPE_HALF)):
            dk.beam(bm, (xp, 0.0, -0.4), (xp, 0.0, gantry), 0.24, 0.5, FRAME, up=(0, 1, 0))
            dk.cbox(bm, (min(xp, xr) - 0.1, -0.3, -0.42), (max(xp, xr) + 0.1, 0.3, -0.22), FRAME, c=0.01, lod=lod)
            _shoe(bm, xr, lod)
        # haul rope rollers on a beam hung from the crossarm beside the rope
        if lod == 0:
            for y in (-1.3, 1.3):
                dk.beam(bm, (c + 0.28, y, gantry), (c + 0.28, y, HAUL_ABOVE - 0.3), 0.1, 0.1, FRAME)
            dk.cbox(bm, (c - 0.1, -1.4, HAUL_ABOVE - 0.36), (c + 0.34, 1.4, HAUL_ABOVE - 0.28), FRAME, c=0.0)
            for i in range(4):
                _roller(bm, c, -0.9 + 0.6 * i, HAUL_ABOVE - 0.14, lod)
        else:
            dk.gbox(bm, (c - 0.1, -1.4, HAUL_ABOVE - 0.36), (c + 0.1, 1.4, HAUL_ABOVE - 0.02), FRAME, step=None)
    for s in (-1, 1):
        c = s * TRACK
        side = "L" if s < 0 else "R"
        pts[f"Saddle_{side}1"] = (c - ROPE_HALF, 0.0, 0.0)
        pts[f"Saddle_{side}2"] = (c + ROPE_HALF, 0.0, 0.0)
        pts[f"Haul_{side}"] = (c, 0.0, HAUL_ABOVE)
    return bm, pts, None


# --- cabins ----------------------------------------------------------------------------------------------------


def door_centres(spec):
    L = spec["length"]
    return [0.0] if spec["doors"] == 1 else [-L / 4, L / 4]


def door_spans(spec):
    return [(c - DOOR_W / 2, c + DOOR_W / 2) for c in door_centres(spec)]


def rounded(a, b, r, seg, extra):
    """Counter-clockwise (from above) points of a rounded rectangle +-a x +-b with corner radius r (seg segments a
    corner), with the extra y values inserted on both long sides (x = +-a)."""
    pts = []
    corners = (((a - r, b - r), 0.0), ((-(a - r), b - r), 90.0), ((-(a - r), -(b - r)), 180.0), (((a - r), -(b - r)), 270.0))
    ys = sorted(extra)
    for i, ((cx, cy), a0) in enumerate(corners):
        for k in range(seg + 1):
            ang = math.radians(a0 + 90.0 * k / seg)
            pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
        if i == 1:      # left side, going -y
            pts += [(-a, y) for y in reversed(ys)]
    pts += [(a, y) for y in ys]   # right side, going +y (closing edge)
    return pts


def _door_gap(ring, i, a, spans):
    n = len(ring)
    (x0, y0), (x1, y1) = ring[i], ring[(i + 1) % n]
    if abs(x0 - x1) > 1e-6 or abs(abs(x0) - a) > 1e-6:
        return False
    ym = (y0 + y1) / 2
    return any(s0 < ym < s1 for s0, s1 in spans)


def ring_band(bm, ring, z0, z1, tag, inward=False, skip=None):
    n = len(ring)
    faces = []
    for i in range(n):
        if skip is not None and skip(i):
            continue
        (x0, y0), (x1, y1) = ring[i], ring[(i + 1) % n]
        out = Vector((y1 - y0, -(x1 - x0), 0.0))
        faces.append(dk._poly(bm, [(x0, y0, z0), (x1, y1, z0), (x1, y1, z1), (x0, y0, z1)], tag, -out if inward else out))
    return faces


def ring_annulus(bm, outer, inner, z, tag, up=True, skip=None, zi=None):
    n = len(outer)
    zi = z if zi is None else zi
    for i in range(n):
        if skip is not None and skip(i):
            continue
        j = (i + 1) % n
        q = [(outer[i][0], outer[i][1], z), (outer[j][0], outer[j][1], z), (inner[j][0], inner[j][1], zi), (inner[i][0], inner[i][1], zi)]
        dk._poly(bm, q, tag, Vector((0, 0, 1 if up else -1)))


def ring_cap(bm, ring, z, tag, up=True):
    return dk._poly(bm, [(x, y, z) for x, y in ring], tag, Vector((0, 0, 1 if up else -1)))


def floor_area(kind):
    spec = TYPES[kind]
    return spec["length"] * spec["width"] - (4 - math.pi) * CORNER_R ** 2


def cabin_body(kind, lod=0):
    """The cabin without its door leaves: a rounded body (corner radius 0.35 m) with the floor, painted lower panels,
    the continuous tinted window band (MogulCoverGlass) framed by a sill and head rail with posts, the upper band and a
    rounded roof edge, inner walls and the ceiling; the grated roof platform with its 1.1 m railing; the hanger (two
    tubes and a yoke braced to the roof) up to the carriage, a bevelled beam with its side frames and the wheels on the
    track ropes and the haul rope clamps; a bumper rail round the floor."""
    spec = TYPES[kind]
    bm, pts = new_bm(), {}
    a, b = spec["width"] / 2, spec["length"] / 2
    seg = 6 if lod == 0 else 2
    spans = door_spans(spec)
    extra = sorted({y for s in spans for y in s})
    ring = rounded(a, b, CORNER_R, seg, extra)
    inner = rounded(a - 0.04, b - 0.04, CORNER_R - 0.04, seg, extra)
    gap = lambda i: _door_gap(ring, i, a, spans)
    # Floor: walkable top (the floor area), underframe sides and bottom.
    ring_cap(bm, ring, 0.0, CABIN_IN)
    ring_cap(bm, ring, -FLOOR_T, STEEL, up=False)
    ring_band(bm, ring, -FLOOR_T, 0.0, STEEL)
    # Walls: lower panels, glass band, upper band; inside faces 4 cm in.
    ring_band(bm, ring, 0.0, WALL_LOW, RED, skip=gap)
    n0 = len(bm.faces)
    ring_band(bm, ring, WALL_LOW, GLASS_TOP, COVER_TAG, skip=gap)
    cover(bm, _new_since(bm, n0))
    ring_band(bm, ring, GLASS_TOP, ROOF_TOP - 0.2, RED)
    # The rounded roof edge: from the wall top in and up to the roof (rings without the door points).
    roof_ring = rounded(a - 0.16, b - 0.16, CORNER_R - 0.1, seg, ())
    edge = rounded(a, b, CORNER_R, seg, ())
    ring_annulus(bm, edge, roof_ring, ROOF_TOP - 0.2, RED, zi=ROOF_TOP)
    ring_cap(bm, roof_ring, ROOF_TOP, CLAD)
    if lod == 0:
        ring_band(bm, inner, 0.0, WALL_LOW, CABIN_IN, inward=True, skip=lambda i: _door_gap(inner, i, a - 0.04, spans))
        ring_band(bm, inner, GLASS_TOP, CEILING, CABIN_IN, inward=True)
    else:
        # LOD1 has no inner walls: close the window band from inside with a dark back face (no lit-interior look).
        ring_band(bm, inner, WALL_LOW, GLASS_TOP, FRAME, inward=True)
    ring_cap(bm, inner, CEILING, CABIN_IN, up=False)
    if lod == 0:
        # Sill and head rails round the window band, posts at the corners, the door jambs and every <= 1.5 m.
        outer = rounded(a + 0.03, b + 0.03, CORNER_R + 0.03, seg, extra)
        og = lambda i: _door_gap(outer, i, a + 0.03, spans)
        for z0, z1 in ((WALL_LOW - 0.06, WALL_LOW + 0.03), (GLASS_TOP - 0.03, GLASS_TOP + 0.06)):
            ring_band(bm, outer, z0, z1, FRAME, skip=og)
            ring_annulus(bm, outer, ring, z1, FRAME, skip=og)
        posts = set()
        for i in range(len(ring)):
            (x0, y0), (x1, y1) = ring[i], ring[(i + 1) % len(ring)]
            straight = abs(x0 - x1) < 1e-6 or abs(y0 - y1) < 1e-6
            if not straight:
                if i % seg == seg // 2 - 1 or seg == 1:
                    posts.add((round(x1, 4), round(y1, 4)))
                continue
            if gap(i):
                continue
            length = math.hypot(x1 - x0, y1 - y0)
            n = max(1, int(math.ceil(length / 1.5 - 1e-6)))
            for k in range(n + 1):
                posts.add((round(x0 + (x1 - x0) * k / n, 4), round(y0 + (y1 - y0) * k / n, 4)))
        for x, y in posts:
            o = Vector((x, y, 0.0))
            d = Vector((x / max(abs(x), 1e-6) if abs(abs(x) - a) < 1e-3 else 0.0, y / max(abs(y), 1e-6) if abs(abs(y) - b) < 1e-3 else 0.0, 0.0))
            if d.length < 0.5:
                d = Vector((x, y, 0)).normalized()
            p = o + d * 0.015
            dk.beam(bm, (p.x, p.y, WALL_LOW), (p.x, p.y, GLASS_TOP), 0.08, 0.06, FRAME, up=tuple(d))
        # Bumper rail round the floor edge.
        bump = rounded(a + 0.06, b + 0.06, CORNER_R + 0.06, seg, ())
        bi = rounded(a, b, CORNER_R, seg, ())
        ring_band(bm, bump, -0.26, -0.14, GALV)
        ring_annulus(bm, bump, bi, -0.14, GALV)
    # Roof platform: a grating slab with a 1.1 m railing.
    px, py = a - 0.6, b - 0.8
    dk.cbox(bm, (-px, -py, ROOF_TOP), (px, py, ROOF_TOP + 0.06), GRATING, c=0.0)
    if lod == 0:
        corners = [(px - 0.05, py - 0.05), (-px + 0.05, py - 0.05), (-px + 0.05, -py + 0.05), (px - 0.05, -py + 0.05)]
        zr = ROOF_TOP + 0.06
        for (x0, y0), (x1, y1) in zip(corners, corners[1:] + corners[:1]):
            length = math.hypot(x1 - x0, y1 - y0)
            n = max(1, round(length / 1.3))
            for k in range(n):
                x, y = x0 + (x1 - x0) * k / n, y0 + (y1 - y0) * k / n
                dk.beam(bm, (x, y, zr), (x, y, zr + 1.1), 0.05, 0.05, GALV)
            for h in (1.1, 0.55):
                dk.beam(bm, (x0, y0, zr + h), (x1, y1, zr + h), 0.05, 0.05, GALV)
    # Hanger: two tubes from the carriage down to a yoke, braced to the roof platform.
    top_z = HANGER + 0.1
    yoke_z = ROOF_TOP + 1.0
    if lod == 0:
        for d in (-0.35, 0.35):
            tube(bm, (0, d, top_z), (0, d, yoke_z), 0.09, STEEL, sides=8)
        lsk.frame_member(bm, (0, -0.8, yoke_z), (0, 0.8, yoke_z), 0.4, 0.3, FRAME, seams=0)
        for sx in (-1, 1):
            for sy in (-1, 1):
                tube(bm, (0, sy * 0.75, yoke_z - 0.1), (sx * (px - 0.3), sy * (py - 0.3), ROOF_TOP + 0.06), 0.06, STEEL, sides=6)
    else:
        dk.beam(bm, (0, 0, top_z), (0, 0, yoke_z), 0.3, 0.3, STEEL)
        dk.gbox(bm, (-(a - 0.6), -b * 0.45, ROOF_TOP), (a - 0.6, b * 0.45, yoke_z), STEEL, step=None, skip=("-z",))
    # Carriage on the track ropes.
    lc = spec["carriage"]
    wr = 0.22
    wz = HANGER + wr + 0.03
    if lod == 0:
        n = spec["wheels"]
        for xr in (-ROPE_HALF, ROPE_HALF):
            for i in range(n):
                y = -lc / 2 + 0.35 + (lc - 0.7) * i / (n - 1)
                lsk.lathe(bm, (xr, y, wz), "x", [(0.0, -0.06), (wr, -0.06), (wr, 0.06), (0.0, 0.06)], 8, TYRE)
            sx = 1 if xr > 0 else -1
            lsk.frame_member(bm, (xr + sx * 0.11, -lc / 2, HANGER + 0.32), (xr + sx * 0.11, lc / 2, HANGER + 0.32), 0.06, 0.45,
                             STEEL, seams=0)
        lsk.frame_member(bm, (0, -lc / 2 + 0.2, HANGER + 0.68), (0, lc / 2 - 0.2, HANGER + 0.68), 1.5, 0.26, RED, seams=0)
        dk.cbox(bm, (-0.3, -0.5, HANGER + 0.05), (0.3, 0.5, HANGER + 0.55), STEEL, c=0.03)
        for d in (-1, 1):
            dk.cbox(bm, (-0.1, min(d * (lc / 2 - 0.5), d * (lc / 2 - 0.2)), HANGER + 0.8),
                    (0.1, max(d * (lc / 2 - 0.5), d * (lc / 2 - 0.2)), HAUL_ABOVE + HANGER + 0.05), GALV, c=0.015)
    else:
        lsk.lathe(bm, (0, 0, wz), "x", [(0.0, -ROPE_HALF - 0.06), (wr, -ROPE_HALF - 0.06), (wr, ROPE_HALF + 0.06),
                                        (0.0, ROPE_HALF + 0.06)], 4, TYRE, phase=math.pi / 4)
        dk.gbox(bm, (-0.75, -lc / 2, HANGER + 0.3), (0.75, lc / 2, HANGER + 0.8), RED, step=None)
    pts["Hanger"] = (0.0, 0.0, HANGER)
    for i, p in enumerate(standing_points(kind)):
        pts[f"Stand_{i + 1:03d}"] = p
    return bm, pts, None


def doors(kind, open_, lod=0):
    """The door leaves of both long sides: per door two 0.9 m leaves (painted lower panel, tinted pane, top rail and
    a rubber edge at the seam). Closed they fill the opening in the wall plane; open they have slid 0.9 m apart,
    0.1 m outside the wall."""
    spec = TYPES[kind]
    bm = new_bm()
    a = spec["width"] / 2
    leaf = DOOR_W / 2
    for s in (-1, 1):
        x = s * (a + (0.1 if open_ else 0.0))
        for c in door_centres(spec):
            for d in (-1, 1):
                y_in = c + d * (leaf if open_ else 0.0)
                y0, y1 = sorted((y_in, y_in + d * leaf))
                if lod == 0:
                    dk.cbox(bm, (x - 0.03, y0 + 0.02, 0.02), (x + 0.03, y1 - 0.02, WALL_LOW), RED, c=0.008)
                    n0 = len(bm.faces)
                    plate(bm, [(x, y0 + 0.04, WALL_LOW), (x, y1 - 0.04, WALL_LOW), (x, y1 - 0.04, GLASS_TOP - 0.06),
                               (x, y0 + 0.04, GLASS_TOP - 0.06)], COVER_TAG, (s, 0, 0), gap=0.004)
                    cover(bm, _new_since(bm, n0))
                    dk.cbox(bm, (x - 0.035, y0 + 0.02, GLASS_TOP - 0.08), (x + 0.035, y1 - 0.02, GLASS_TOP - 0.01), FRAME, c=0.008)
                    ye = y1 - 0.04 if d > 0 else y0 + 0.04
                    dk.cbox(bm, (x - 0.03, ye - 0.03, WALL_LOW), (x + 0.03, ye + 0.03, GLASS_TOP - 0.08), FRAME, c=0.0)
                    yi = y0 + 0.03 if d > 0 else y1 - 0.03     # rubber edge at the seam
                    dk.cbox(bm, (x - 0.025, yi - 0.02, 0.04), (x + 0.025, yi + 0.02, GLASS_TOP - 0.08), RUBBER, c=0.0)
                else:
                    dk._poly(bm, [(x, y0, 0.02), (x, y1, 0.02), (x, y1, WALL_LOW), (x, y0, WALL_LOW)], RED, Vector((s, 0, 0)))
                    n0 = len(bm.faces)
                    dk._poly(bm, [(x, y0, WALL_LOW), (x, y1, WALL_LOW), (x, y1, GLASS_TOP), (x, y0, GLASS_TOP)], COVER_TAG,
                             Vector((s, 0, 0)))
                    cover(bm, _new_since(bm, n0))
    return bm, {}, None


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
