"""Fixed-grip chair lift kit at the look-and-feel detail level (game-art-detail-chair-lifts design D1-D9; look-and-feel
§7.2): stations, bullwheels, tower pieces and chairs for the Double, Triple and Quad, on the foundation's detail kit
(`dk`), the shared lift-station kit (`lsk`) and the shared lift-line kit (`llk`). Only what is chair-specific lives
here: the station layouts, portal and canopy, bullwheel, machine house, counterweight tower, the tower heads and the
chairs.

Run inside Blender with art/blender, art/blender/lifts and art/blender/lifts/chair on sys.path. Every part function
returns detail-kit bmeshes; `build_chair.py` finishes, bakes and exports them.

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  CABLE_HEIGHT (3.2 m) and a diameter equal to the gauge (rim 5 cm beyond). Base: the line leaves towards +Y, the
  load line is LOAD_LINE (3 m) past the up-side tangent. Top: the line arrives from -Y, the unloading ramp's top edge
  is UNLOAD_BEFORE (4 m) before the up-side tangent. Grip-to-seat is 2.7 m, so the seat passes 0.5 m above the
  loading area and the ramp edge (both z = 0).
- Tower pieces: Foundation, MastSegment (a 1 m cone from MAST_RADIUS to MAST_RADIUS * MAST_TAPER; segment k is
  scaled by MAST_TAPER^k in X/Y) and Ladder (1 m, placed unscaled at the mast face of each segment, MAST_FACE * taper^k
  towards -Y) stand on the ground at the mast axis; a Head's pivot is the cable point and its sleeve reaches
  HEAD_OFFSET (2 m) below it, so a tower of height h has h - 2 segments. Sheaves sit at x = +-gauge/2: under the
  cable (Support) or above it (Compression).
- Chairs: pivot at the grip on the cable, hanging along -Z, facing +Y. Seat surface at z = -2.7. Sitting points are
  child empties SitPoint_1..n in the middle of each place.
"""
import math

from mathutils import Vector

import detail_kit as dk
import lift_line_kit as llk
import lift_station_kit as lsk

CABLE_HEIGHT = 3.2
GRIP_TO_SEAT = 2.7
HEAD_OFFSET = 2
LOAD_LINE = 3.0
UNLOAD_BEFORE = 4.0
MAST_RADIUS = 0.34
MAST_TAPER = 0.985
MAST_SIDES = 8
MAST_FACE = MAST_RADIUS * math.cos(math.pi / MAST_SIDES)   # the mast's -Y face at its foot (the ladder's pivot)

PAINT = ("chair-steel", "metal")
GALV = lsk.GALV
STEEL = lsk.STEEL
RUBBER = lsk.RUBBER
CONCRETE = lsk.CONCRETE
CUSHION = ("cushion", "fabric")
SLAT = ("timber", "plain")
WEIGHT = ("counterweight", "concrete")
CLADDING = ("slate", "metal")
MOTOR = ("motor-green", "metal")
CANOPY_ROOF = ("slate", "metal", True)
HOUSE_ROOF = lsk.ROOF
LOAD_MARK = ("lift-yellow", "plain")
FLOOR = ("rubber", "plain")

TYPES = {
    # name: gauge, seats, seat width (spec: 1.1-1.3 / 1.6-1.9 / 2.1-2.5 m)
    "Double": {"gauge": 4.0, "seats": 2, "width": 1.2},
    "Triple": {"gauge": 4.6, "seats": 3, "width": 1.75},
    "Quad": {"gauge": 5.2, "seats": 4, "width": 2.3},
}


def gable_roof(bm, cx, cy, length, span, eave_z, along="x", pitch=25.0, over=0.3, t=0.14, tag=HOUSE_ROOF,
               fascia=lsk.TRIM, snow_seed=0, lod=0):
    """A pitched roof (two slabs, ridge along `along`) over a `length` x `span` rectangle whose walls end at eave_z,
    fascia boards along the eaves, and its Heavy cap with the drooping lip (look-and-feel §8.5)."""
    tn = math.tan(math.radians(pitch))
    half = span / 2
    ridge = eave_z + tn * half

    def p(a, s, z):
        return Vector((cx + a, cy + s, z)) if along == "x" else Vector((cx + s, cy + a, z))

    a0, a1 = -length / 2 - over, length / 2 + over
    for sgn in (-1, 1):
        ze = eave_z - tn * over
        n = Vector((0, sgn * math.sin(math.radians(pitch)), math.cos(math.radians(pitch))))
        if along != "x":
            n = Vector((n.y, 0, n.z))
        e = p(0, sgn * (half + over), ze) + n * (t / 2)
        r = p(0, 0, ridge) + n * (t / 2)
        dk.beam(bm, e, r, length + 2 * over, t, tag, up=n)
        dk.beam(bm, p(a0, sgn * (half + over), ze - 0.02), p(a1, sgn * (half + over), ze - 0.02), 0.04, 0.18, fascia,
                c=0.008, lod=lod)
    dk.roof_cap(bm, cx, cy, length, span, eave_z, along=along, pitch=pitch, over_side=over, over_gable=over, thick=t,
                stations=8, seed=snow_seed, lod=lod)
    return ridge


# --- stations ---------------------------------------------------------------------------------------------------


def bullwheel(gauge, lod=0):
    """The turning bullwheel (a separate part the view spins): a bevelled rim with the cable groove at radius gauge/2
    and height CABLE_HEIGHT (rim 5 cm beyond), spokes and a hub. Pivot on the ground under the axis."""
    bm = dk.new_bmesh()
    r = gauge / 2
    h = CABLE_HEIGHT
    if lod == 0:
        rim = [(r - 0.16, -0.12), (r + 0.03, -0.12), (r + 0.05, -0.10), (r + 0.05, -0.05), (r, 0.0),
               (r + 0.05, 0.05), (r + 0.05, 0.10), (r + 0.03, 0.12), (r - 0.16, 0.12)]
        lsk.lathe(bm, (0, 0, h), "z", rim, 28, GALV)
        lsk.lathe(bm, (0, 0, h), "z", [(0.0, -0.2), (0.34, -0.2), (0.38, -0.16), (0.38, 0.24), (0.34, 0.28),
                                       (0.0, 0.28)], 12, STEEL)
        for i in range(8):
            a = 2 * math.pi * i / 8
            d = Vector((math.cos(a), math.sin(a), 0))
            lsk.frame_member(bm,Vector((0, 0, h + 0.04)) + d * 0.36, Vector((0, 0, h + 0.04)) + d * (r - 0.15),
                             0.1, 0.16, PAINT, seams=None)
    else:
        lsk.lathe(bm, (0, 0, h), "z", [(r - 0.16, -0.12), (r + 0.05, -0.12), (r + 0.05, 0.12), (r - 0.16, 0.12)], 10, GALV)
        for a in (0.0, math.pi / 2):
            d = Vector((math.cos(a), math.sin(a), 0)) * (r - 0.15)
            dk.beam(bm, Vector((0, 0, h)) - d, Vector((0, 0, h)) + d, 0.12, 0.16, PAINT)
    return bm


def _portal(bm, gauge, behind, lod):
    """Steel portal: two legs on a concrete block behind the wheel, a girder over it carrying the shaft and the
    gearbox, braces, and the canopy on its rafters (shallow gable, ridge along the line). Returns the girder top."""
    r = gauge / 2
    yl = behind * (r + 1.1)
    top = 4.6
    lsk.concrete_base(bm, (-1.8, yl - 0.5, 0.0), (1.8, yl + 0.5, 0.35), plinth_h=0.12, lod=lod)
    for x in (-1.3, 1.3):
        lsk.frame_member(bm, (x, yl, 0.35), (x, yl, top), 0.32, 0.32, PAINT, up=(0, 1, 0), lod=lod)
    lsk.frame_member(bm, (-1.6, yl, top), (1.6, yl, top), 0.34, 0.34, PAINT, lod=lod)
    lsk.frame_member(bm, (0, yl, top), (0, -behind * 0.6, top), 0.5, 0.4, PAINT, lod=lod)
    if lod == 0:
        lsk.lathe(bm, (0, 0, 0), "z", [(0.0, CABLE_HEIGHT + 0.28), (0.16, CABLE_HEIGHT + 0.28), (0.16, top - 0.2),
                                       (0.0, top - 0.2)], 8, STEEL)
        for x in (-1.3, 1.3):
            lsk.frame_member(bm, (x, yl, 0.7), (-x * 0.2, yl, top - 0.3), 0.16, 0.16, PAINT, up=(0, 1, 0), seams=None)
    # canopy: posts at the four corners, eave beams, rafters, a shallow gable roof
    c = r + 1.5
    eave = 5.7
    for x in (-c + 0.15, c - 0.15):
        for y in (-c + 0.15, c - 0.15):
            if lod == 0 or y * behind > 0:
                lsk.frame_member(bm, (x, y, top if abs(y - yl) < 0.6 else 0.35), (x, y, eave - 0.25), 0.18, 0.18,
                                 PAINT, up=(0, 1, 0), seams=None, lod=lod)
    for x in (-c, c):
        lsk.frame_member(bm, (x, -c, eave - 0.12), (x, c, eave - 0.12), 0.16, 0.24, PAINT, seams=2.0, lod=lod)
    if lod == 0:
        for y in (-c, c):
            lsk.frame_member(bm, (-c, y, eave - 0.12), (c, y, eave - 0.12), 0.16, 0.24, PAINT, seams=2.0)
        for i in range(1, 4):
            y = -c + 2 * c * i / 4
            dk.beam(bm, (-c, y, eave - 0.05), (c, y, eave - 0.05), 0.1, 0.1, PAINT)
        # concrete footings of the free canopy posts
        for x in (-c + 0.15, c - 0.15):
            y = -behind * (c - 0.15)
            dk.cbox(bm, (x - 0.3, y - 0.3, 0.0), (x + 0.3, y + 0.3, 0.35), CONCRETE, c=0.02)
    gable_roof(bm, 0.0, 0.0, 2 * c, 2 * c, eave, along="y", pitch=14.0, over=0.25, t=0.12, tag=CANOPY_ROOF,
               fascia=PAINT, snow_seed=31, lod=lod)
    return top


def _drive(bm, gauge, lod):
    """Gearbox housing over the wheel shaft on the girder and the large electric motor lying along the girder
    behind it, with cooling ribs, a fan cowl and a terminal box."""
    r = gauge / 2
    lsk.housing(bm, (-0.55, -0.55, 4.77), (0.55, 0.55, 5.45), CLADDING, seams_along="x", every=0.55, lod=lod)
    m0, m1 = -(r + 0.5), -0.6
    mz = 5.15
    if lod == 0:
        prof = [(0.0, m0), (0.42, m0)]
        for k in range(6):
            yc = m0 + (m1 - m0) * (0.12 + 0.15 * k)
            prof += [(0.42, yc - 0.035), (0.47, yc - 0.035), (0.47, yc + 0.035), (0.42, yc + 0.035)]
        prof += [(0.42, m1), (0.0, m1)]
        lsk.lathe(bm, (0, 0, mz), "y", prof, 16, MOTOR)
        lsk.lathe(bm, (0, 0, mz), "y", [(0.0, m0 - 0.28), (0.36, m0 - 0.28), (0.36, m0), (0.0, m0)], 12, CLADDING)
        lsk.housing(bm, (0.38, (m0 + m1) / 2 - 0.2, mz - 0.1), (0.6, (m0 + m1) / 2 + 0.2, mz + 0.25), CLADDING, lod=lod)
        lsk.lathe(bm, (0, 0, mz), "y", [(0.0, m1), (0.1, m1), (0.1, -0.55), (0.0, -0.55)], 6, STEEL)
    else:
        lsk.lathe(bm, (0, 0, mz), "y", [(0.0, m0), (0.42, m0), (0.42, m1), (0.0, m1)], 6, MOTOR)


def _machine_house(bm, gauge, lod):
    """Steel-clad machine house behind the drive on a concrete base with steps, its service door towards the
    portal, a louvred vent, and a pitched roof with its Heavy cap. Returns the roof's ridge z."""
    r = gauge / 2
    y0, y1 = -(r + 9.6), -(r + 5.0)
    z0 = lsk.concrete_base(bm, (-2.5, y0, 0.0), (2.5, y1, 0.4), plinth_h=0.12, steps=[("back", 1.2, 1.0)], lod=lod)
    lsk.housing(bm, (-2.4, y0 + 0.1, z0), (2.4, y1 - 0.1, z0 + 3.0), CLADDING, seams_along="y", every=0.9, lod=lod)
    if lod == 0:
        dk.wbox(bm, "back", y1 - 0.1, 0.7, 1.7, z0, z0 + 2.1, -0.02, 0.03, ("graphite", "metal"), c=0.01)  # door
        dk.wbox(bm, "back", y1 - 0.1, 1.15, 1.25, z0 + 0.95, z0 + 1.05, 0.03, 0.08, STEEL)
        for side, pos in (("left", -2.4), ("right", 2.4)):
            dk.wbox(bm, side, pos, (y0 + y1) / 2 - 0.5, (y0 + y1) / 2 + 0.5, z0 + 1.9, z0 + 2.5, -0.01, 0.03,
                    ("graphite", "louvre"), c=0.0)
    return gable_roof(bm, 0.0, (y0 + y1) / 2, y1 - y0 - 0.2, 4.8, z0 + 3.0, along="y", pitch=26.0, over=0.35,
                      snow_seed=41, lod=lod)


def _hut(bm, x0, x1, y0, y1, door_side, windows, seed, steps_side, lod):
    """The shared operator hut on its own concrete base with steps (lamp and windows stay dark)."""
    a = (x0 + x1) / 2 if steps_side in ("front", "back") else (y0 + y1) / 2
    z0 = lsk.concrete_base(bm, (x0, y0, 0.0), (x1, y1, 0.4), plinth_h=0.12, steps=[(steps_side, a, 1.0)], lod=lod)
    n0 = len(bm.faces)
    lsk.operator_hut(bm, x0 + 0.1, x1 - 0.1, y0 + 0.1, y1 - 0.1, z0, wall_h=2.4, door_side=door_side, windows=windows,
                     over=0.3, snow_seed=seed, lod=lod)
    return n0


def base_station(gauge, lod=0):
    """Drive station (design D3): concrete pad, portal and canopy over the wheel, gearbox and motor on the girder,
    machine house behind, the loading area on the up side with its load line and railings, the maze in front of it,
    the operator hut beside the loading area and the lift sign. Returns (body, sign)."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    n0 = len(bm.faces)
    _portal(bm, gauge, -1, lod)
    _machine_house(bm, gauge, lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    _drive(bm, gauge, lod)
    # loading area: a concrete deck at ground level, the rubber mat and the load line under the up cable
    dk.gbox(bm, (r - 1.6, -1.2, -0.3), (r + 1.6, 5.0, 0.0), CONCRETE, step=None if lod else dk.GRID_STEP, skip=("-z",))
    dk.cbox(bm, (r - 1.4, -0.8, 0.0), (r + 1.4, 4.6, 0.01), FLOOR, c=0.0)
    if lod == 0:
        dk.cbox(bm, (r - 1.4, LOAD_LINE - 0.06, 0.01), (r + 1.4, LOAD_LINE + 0.06, 0.02), LOAD_MARK, c=0.0)
    lsk.railing(bm, (r + 1.7, -1.0, 0.0), (r + 1.7, 4.8, 0.0), lod=lod)
    lsk.railing(bm, (r - 1.7, 1.2, 0.0), (r - 1.7, 4.8, 0.0), lod=lod)
    # the maze leads down to the loading area from the outside
    lsk.maze(bm, r - 1.0, r + 4.8, -4.6, 3, lane_w=0.95, open_end="x0", lod=lod)
    _hut(bm, r + 2.4, r + 5.0, -0.8, 2.4, "left", ("left", "back"), 11, "right", lod)
    if lod == 0:
        lsk.lift_sign(bm, sign, r + 3.4, -5.0, lod=lod)
    else:
        dk.cbox(bm, (r + 2.9, -5.0, 1.6), (r + 3.9, -4.95, 2.3), lsk.SIGN_BOARD, c=0.0)
    lsk.unlit(bm)
    return bm, sign


def _counterweight(bm, y0, lod):
    """Counterweight tower behind the top wheel: four posts with braces, two guide rails with the concrete weight
    hanging between them, a sheave on top under a small pitched roof with its cap, and a ladder up one side."""
    ya, yb = y0, y0 + 2.4
    height = 9.0
    lsk.concrete_base(bm, (-1.3, ya - 0.3, 0.0), (1.3, yb + 0.3, 0.35), plinth_h=0.12, lod=lod)
    for x in (-1.0, 1.0):
        for y in (ya, yb):
            lsk.frame_member(bm, (x, y, 0.35), (x, y, height), 0.2, 0.2, PAINT, up=(0, 1, 0), seams=3.0, lod=lod)
    if lod == 0:
        for z0, z1 in ((0.5, 3.0), (3.0, 6.0), (6.0, height)):
            for x in (-1.0, 1.0):
                dk.beam(bm, (x, ya, z0), (x, yb, z1), 0.08, 0.08, PAINT)
            dk.beam(bm, (-1.0, yb, z0), (1.0, yb, z1), 0.08, 0.08, PAINT)
        for x in (-0.6, 0.6):
            dk.beam(bm, (x, (ya + yb) / 2, 0.35), (x, (ya + yb) / 2, height), 0.08, 0.12, GALV)
    lsk.housing(bm, (-1.15, ya - 0.15, height), (1.15, yb + 0.15, height + 0.25), PAINT, lod=lod)
    dk.cbox(bm, (-0.5, ya + 0.35, 3.2), (0.5, yb - 0.35, 5.8), WEIGHT, c=0.04, lod=lod)
    if lod == 0:
        cy = (ya + yb) / 2
        lsk.lathe(bm, (0, cy, height + 0.75), "x", [(0.0, -0.1), (0.5, -0.1), (0.5, 0.1), (0.0, 0.1)], 14, GALV)
        dk.tube(bm, [(0, cy, 5.8), (0, cy, height + 0.25)], 0.03, RUBBER, sides=4, caps=False)
        llk.ladder(bm, (1.1, ya - 0.1, 0.35), length=height - 0.35, standoff=0.05, bracket=False)
    gable_roof(bm, 0.0, (ya + yb) / 2, yb - ya + 0.3, 2.3, height + 1.35, along="x", pitch=24.0, over=0.2, t=0.1,
               tag=CANOPY_ROOF, fascia=PAINT, snow_seed=53, lod=lod)
    if lod == 0:
        for x in (-1.0, 1.0):
            for y in (ya, yb):
                dk.beam(bm, (x, y, height + 0.25), (x * 0.9, y, height + 1.35), 0.08, 0.08, PAINT)


def top_station(gauge, lod=0):
    """Return station (design D3): portal and canopy over the wheel with the bearing housing, the counterweight
    tower behind, the operator hut on the down side and the unloading ramp on the up side, its top edge
    UNLOAD_BEFORE before the wheel tangent at z = 0, sloping away from the line with railings both sides, and the
    lift sign. Returns (body, sign)."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    n0 = len(bm.faces)
    _portal(bm, gauge, 1, lod)
    _counterweight(bm, r + 2.6, lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    lsk.housing(bm, (-0.5, -0.5, 4.77), (0.5, 0.5, 5.25), CLADDING, lod=lod)       # bearing housing
    # unloading: a deck under the up cable to the edge, then the ramp falling away from the line (+X)
    edge = -UNLOAD_BEFORE
    y0 = edge - 3.6
    dk.gbox(bm, (r - 1.4, y0, -0.6), (r + 1.4, edge, 0.0), lsk.DECK, step=None if lod else dk.GRID_STEP, skip=("-z",))
    if lod == 0:
        dk.cbox(bm, (r - 1.4, edge - 0.06, 0.0), (r + 1.4, edge + 0.06, 0.012), LOAD_MARK, c=0.0)
        # a concrete kerb ties the deck to the canopy footings (design review)
        dk.cbox(bm, (r - 1.7, y0 - 0.2, -0.6), (r - 1.4, edge + 0.3, 0.08), CONCRETE, c=0.02)
        dk.cbox(bm, (r - 1.4, y0 - 0.2, -0.6), (r + 1.4, y0, 0.08), CONCRETE, c=0.02)
    x0, x1 = r + 1.4, r + 6.4
    zr = -1.3
    dk.beam(bm, (x0, (y0 + edge) / 2, -0.04), (x1, (y0 + edge) / 2, zr - 0.04), edge - y0, 0.08, lsk.DECK,
            up=Vector((math.sin(math.atan2(-zr, x1 - x0)), 0, math.cos(math.atan2(-zr, x1 - x0)))), lod=lod)
    for y, out in ((y0, -1), (edge, 1)):
        dk._poly(bm, [(x0, y, -0.6), (x1, y, zr - 0.6), (x1, y, zr - 0.08), (x0, y, -0.08)], lsk.TRIM, Vector((0, out, 0)))
        lsk.railing(bm, (x0, y - out * 0.05, 0.0), (x1, y - out * 0.05, zr), lod=lod)
    lsk.railing(bm, (r - 1.5, y0 - 0.05, 0.0), (x0, y0 - 0.05, 0.0), lod=lod)
    _hut(bm, -(r + 5.0), -(r + 2.4), -3.4, -0.2, "right", ("right", "front"), 23, "front", lod)
    if lod == 0:
        lsk.lift_sign(bm, sign, -(r + 1.2), -4.8, lod=lod)
    else:
        dk.cbox(bm, (-(r + 1.7), -4.8, 1.6), (-(r + 0.7), -4.75, 2.3), lsk.SIGN_BOARD, c=0.0)
    lsk.unlit(bm)
    return bm, sign


# --- towers -----------------------------------------------------------------------------------------------------


def tower_foundation(lod=0):
    bm = dk.new_bmesh()
    llk.foundation(bm, half=0.8, top=0.5, flange_r=MAST_RADIUS + 0.1, lod=lod)
    return bm


def tower_mast_segment(lod=0):
    bm = dk.new_bmesh()
    llk.mast_segment(bm, MAST_RADIUS, MAST_TAPER, PAINT, sides=MAST_SIDES, lod=lod)
    return bm


def tower_ladder(lod=0):
    bm = dk.new_bmesh()
    llk.ladder(bm, (0, 0, 0), 1.0, lod=lod)
    return bm


def tower_head(gauge, compression, lod=0):
    """Sleeve over the mast top, crossarm, a sheave train under (support) or over (compression) each cable at
    x = +-gauge/2 on its hanger, and a work platform with a railing under the crossarm, reached by the ladder.
    Pivot = cable point."""
    bm = dk.new_bmesh()
    r = gauge / 2
    arm = -1.15 if not compression else 1.15
    llk.sleeve(bm, -HEAD_OFFSET - 0.25, arm, MAST_RADIUS + 0.03, 0.26, PAINT, lod=lod)
    lsk.frame_member(bm, (-(r + 0.45), 0, arm), (r + 0.45, 0, arm), 0.34, 0.4, PAINT, seams=None, lod=lod)
    for sx in (-1, 1):
        x = sx * r
        rocker = llk.sheave_train(bm, x, compression, wheels=4, spacing=0.48, radius=0.19, lod=lod)
        dk.beam(bm, (x, 0, arm), (x, 0, rocker), 0.16, 0.16, PAINT, lod=lod)
    # work platform under the crossarm on the ladder side, at the mast's top
    pz = -1.95 if not compression else -1.25         # support: clear of the crossarm, at the ladder's top
    if lod == 0:
        llk.work_platform(bm, -(r + 0.3), r + 0.3, -1.0, -0.3, pz, rail=PAINT, lod=lod)
        for x in (-(r * 0.6), r * 0.6):
            dk.beam(bm, (x, -0.3, pz - 0.06), (x * 0.25, 0, arm if not compression else pz - 0.5), 0.07, 0.07, PAINT)
    else:
        dk.cbox(bm, (-(r + 0.3), -1.0, pz - 0.06), (r + 0.3, -0.3, pz), llk.GRATE, c=0.0)
    return bm


# --- chairs -----------------------------------------------------------------------------------------------------


def sitting_points(width, seats):
    """Middle of each place on the seat surface, in the chair frame (grip at the origin, facing +Y)."""
    return [(-width / 2 + width / seats * (i + 0.5), 0.02, -GRIP_TO_SEAT) for i in range(seats)]


def chair(width, seats, bar_down, lod=0):
    """Grip, hanger arm, seat frame, seat (timber slats on the Double, a padded cushion per place on the Triple and
    Quad), backrest, armrests and the restraint bar with its footrest up (raised above the backrest) or down (in
    front of the seat at lap height, footrest below). Bevels only on the seat and backrest (design D5)."""
    bm = dk.new_bmesh()
    s = -GRIP_TO_SEAT
    half = width / 2
    if bar_down:
        bar, foot = (0.42, s + 0.38), (0.55, s - 0.42)
    else:
        bar, foot = (-0.3, s + 1.3), (-0.05, s + 1.6)
    if lod > 0:
        # far away: hanger, one seat, one backrest and the bar, so the seat count still reads by width
        dk.beam(bm, (0, 0, 0.05), (0, -0.42, s + 0.6), 0.1, 0.1, PAINT)
        dk.cbox(bm, (-half, -0.26, s - 0.09), (half, 0.28, s), CUSHION if seats > 2 else SLAT, c=0.0)
        dk.cbox(bm, (-half, -0.44, s), (half, -0.34, s + 0.6), CUSHION if seats > 2 else SLAT, c=0.0)
        llk.restraint_bar(bm, half, (-0.42, s + 0.55), bar, foot, PAINT, lod=1)
        return bm
    llk.grip(bm)
    llk.hanger(bm, [(0, 0, -0.3), (0, -0.05, s + 1.0), (0, -0.46, s + 0.6)], tag=PAINT)
    # seat frame: a cross tube behind the backrest, side frames under the seat
    dk.beam(bm, (-half - 0.04, -0.46, s + 0.6), (half + 0.04, -0.46, s + 0.6), 0.07, 0.07, PAINT)
    for x in (-half - 0.04, half + 0.04):
        dk.beam(bm, (x, -0.46, s + 0.6), (x, -0.36, s - 0.12), 0.05, 0.05, PAINT)
        dk.beam(bm, (x, -0.36, s - 0.12), (x, 0.3, s - 0.12), 0.05, 0.05, PAINT)
    if seats == 2:
        # Double: timber slats across the whole seat and backrest
        for i in range(4):
            y0 = -0.26 + 0.135 * i
            dk.cbox(bm, (-half, y0, s - 0.05), (half, y0 + 0.11, s), SLAT, c=0.012)
        for i in range(3):
            z0 = s + 0.08 + 0.18 * i
            t0 = 0.08 + 0.18 * i
            dk.beam(bm, (-half, -0.34 - 0.13 * t0, z0), (half, -0.34 - 0.13 * t0, z0), 0.04, 0.13, SLAT,
                    up=(0, -0.13, 1.0))         # unbevelled: the Double's chair budget is 450 (design D10)
    else:
        gap = 0.04
        place = width / seats
        for i in range(seats):
            x0 = -half + place * i + gap / 2
            x1 = x0 + place - gap
            dk.cbox(bm, (x0, -0.26, s - 0.1), (x1, 0.28, s), CUSHION, c=0.02)
            dk.beam(bm, ((x0 + x1) / 2 - (x1 - x0) / 2, -0.38, s + 0.33), ((x0 + x1) / 2 + (x1 - x0) / 2, -0.38, s + 0.33),
                    0.08, 0.56, CUSHION, up=(0, -0.13, 1.0), c=0.02)
    for x in (-half - 0.04, half + 0.04):
        dk.beam(bm, (x, -0.42, s + 0.3), (x, 0.2, s + 0.24), 0.05, 0.06, PAINT)        # armrest
        dk.beam(bm, (x, 0.2, s + 0.24), (x, 0.24, s - 0.12), 0.04, 0.04, PAINT)
    llk.restraint_bar(bm, half + 0.06, (-0.46, s + 0.6), bar, foot, PAINT, lod=0)
    return bm
