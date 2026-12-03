"""Fixed-grip chairlift kit (assets-chair-lift-elements design §6): stations, bullwheels, tower pieces and chairs
for the Double, Triple and Quad.

Run inside Blender with art/blender, art/blender/lifts/tow and art/blender/lifts/chair on sys.path. Every part
function returns (bmesh, tags): each face's look is a palette swatch name, or ROOF for the snow-collecting roof slot.
The primitives (box, beam, cylinder, ring, hut, merge, finish) are shared with the tow kit.

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  CABLE_HEIGHT (3.2 m) and a diameter equal to the gauge. Base: the line leaves towards +Y, the load line is 3 m
  past the up-side tangent (y = +3). Top: the line arrives from -Y, the unloading point is 4 m before the up-side
  tangent (y = -4). Grip-to-seat is 2.7 m, so the seat passes 0.5 m above the loading area and the ramp edge (z = 0).
- Tower pieces: Foundation and MastSegment (1 m, stacked, never scaled) stand on the ground at the mast axis; a
  Head's pivot is the cable point and its mast socket is HEAD_OFFSET (2 m) below it, so a tower of height h has
  h - 2 segments. Sheaves sit at x = +-gauge/2: under the cable (Support) or above it (Compression).
- Chairs: pivot at the grip on the cable, hanging along -Z, facing +Y. Seat surface at z = -2.7. Sitting points are
  child empties SitPoint_1..n in the middle of each place.
"""
import math

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb
import tow_kit as tk
from tow_kit import ROOF, beam, box, cylinder, hexa, ring

CABLE_HEIGHT = 3.2
GRIP_TO_SEAT = 2.7
HEAD_OFFSET = 2
LOAD_LINE = 3.0
UNLOAD_BEFORE = 4.0

STEEL = "chair-steel"
CUSHION = "cushion"
WEIGHT = "counterweight"

TYPES = {
    # name: gauge, seats, seat width (spec: 1.1-1.3 / 1.6-1.9 / 2.1-2.5 m)
    "Double": {"gauge": 4.0, "seats": 2, "width": 1.2},
    "Triple": {"gauge": 4.6, "seats": 3, "width": 1.75},
    "Quad": {"gauge": 5.2, "seats": 4, "width": 2.3},
}


def _quad(bm, tags, pts, swatch, two_sided=False):
    vs = [bm.verts.new(p) for p in pts]
    f = bm.faces.new(vs)
    tags[f] = swatch
    faces = [f]
    if two_sided:
        b = bm.faces.new([bm.verts.new(p) for p in reversed(pts)])
        tags[b] = swatch
        faces.append(b)
    return faces


def _wedge(bm, tags, x0, x1, y0, y1, z_low, z_top0, z_top1, swatch):
    """A block whose top slopes in X from z_top0 at x0 to z_top1 at x1, bottom at z_low (a ramp)."""
    return hexa(bm, tags, [(x0, y0, z_low), (x1, y0, z_low), (x1, y1, z_low), (x0, y1, z_low),
                           (x0, y0, z_top0), (x1, y0, z_top1), (x1, y1, z_top1), (x0, y1, z_top0)], swatch)


def _gable(bm, tags, x0, x1, y0, y1, eave, pitch_deg=25.0, over=0.4, along="y", t=0.18):
    """A gable roof (two ROOF slabs) over a rectangle, ridge along `along`, and its gable triangles."""
    if along == "y":
        cx, half = (x0 + x1) / 2, (x1 - x0) / 2 + over
        rise = math.tan(math.radians(pitch_deg)) * (x1 - x0) / 2
        ya, yb = y0 - over, y1 + over
        ze = eave - math.tan(math.radians(pitch_deg)) * over
        for sign in (-1, 1):
            xe = cx + sign * half
            hexa(bm, tags, [(xe, ya, ze), (xe, yb, ze), (cx, yb, eave + rise), (cx, ya, eave + rise),
                            (xe, ya, ze + t), (xe, yb, ze + t), (cx, yb, eave + rise + t), (cx, ya, eave + rise + t)], ROOF)
        return eave + rise
    cy, half = (y0 + y1) / 2, (y1 - y0) / 2 + over
    rise = math.tan(math.radians(pitch_deg)) * (y1 - y0) / 2
    xa, xb = x0 - over, x1 + over
    ze = eave - math.tan(math.radians(pitch_deg)) * over
    for sign in (-1, 1):
        ye = cy + sign * half
        hexa(bm, tags, [(xa, ye, ze), (xb, ye, ze), (xb, cy, eave + rise), (xa, cy, eave + rise),
                        (xa, ye, ze + t), (xb, ye, ze + t), (xb, cy, eave + rise + t), (xa, cy, eave + rise + t)], ROOF)
    return eave + rise


# --- stations ---------------------------------------------------------------------------------------------------


def bullwheel(gauge, lod=0):
    """The turning bullwheel (a separate part the view spins): rim with the cable groove at radius gauge/2 and
    height CABLE_HEIGHT, hub and spokes. Pivot on the ground under the axis."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    h = CABLE_HEIGHT
    seg = 28 if lod == 0 else 10
    ring(bm, tags, (0, 0), r - 0.16, r + 0.05, h - 0.12, h + 0.12, seg, "galvanised")
    spokes = 8 if lod == 0 else 2
    for i in range(spokes):
        a = math.pi * i / spokes
        p0 = ((r - 0.14) * math.cos(a), (r - 0.14) * math.sin(a), h + 0.1)
        p1 = (-(r - 0.14) * math.cos(a), -(r - 0.14) * math.sin(a), h + 0.1)
        beam(bm, tags, p0, p1, 0.12, STEEL, 0.16)
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.38, h - 0.05, h + 0.45, 12, "steel")
    return bm, tags


def _portal(bm, tags, gauge, behind, lod):
    """Steel portal: two legs behind the wheel, a girder over it carrying the shaft, and the canopy roof."""
    r = gauge / 2
    yl = behind * (r + 1.1)
    top = 4.6
    w = 0.32 if lod == 0 else 0.4
    for x in (-1.3, 1.3):
        if lod == 0:
            box(bm, tags, (x - 0.35, yl - 0.35, 0.0), (x + 0.35, yl + 0.35, 0.3), "concrete")
        beam(bm, tags, (x, yl, 0.3), (x, yl, top), w, STEEL)
    beam(bm, tags, (-1.5, yl, top), (1.5, yl, top), w, STEEL)
    beam(bm, tags, (0, yl, top), (0, -behind * 0.6, top), 0.5, STEEL, 0.4)
    if lod == 0:
        # The shaft down to the hub, braces in the portal and rafters under the canopy.
        cylinder(bm, tags, (0, 0, 0), "z", 0.18, CABLE_HEIGHT + 0.4, top, 8, "steel")
        for x in (-1.3, 1.3):
            beam(bm, tags, (x, yl, 0.6), (-x * 0.2, yl, top - 0.3), 0.14, STEEL)
        for i in range(7):
            y = -(r + 1.3) + (2 * r + 2.6) * i / 6
            beam(bm, tags, (-(r + 1.3), y, 5.35), (r + 1.3, y, 5.35), 0.12, STEEL, 0.2)
        for x in (-(r + 1.3), r + 1.3):
            beam(bm, tags, (x, -(r + 1.3), 5.35), (x, r + 1.3, 5.35), 0.14, STEEL, 0.2)
            beam(bm, tags, (x, yl, top), (x, yl, 5.35), 0.16, STEEL)
    # Canopy on posts, ridge along the line.
    c = r + 1.5
    eave = 5.7
    box(bm, tags, (-c, -c, eave - 0.25), (c, c, eave), STEEL)
    _gable(bm, tags, -c, c, -c, c, eave, pitch_deg=18.0, over=0.2, along="y")


def _platform(bm, tags, x0, x1, y0, y1):
    box(bm, tags, (x0, y0, -0.6), (x1, y1, 0.0), "concrete")


def _hut(bm, tags, x0, x1, y0, y1, window_x, lod):
    """Timber operator hut (tow kit), plus a window onto the loading area or ramp on the given X side."""
    tk.hut(bm, tags, x0, x1, y0, y1, 2.5, pitch=32.0, lod=lod, door_side="+x" if window_x < 0 else "-x", window_side="+y")
    if lod == 0:
        x = x0 if window_x < 0 else x1
        out = -0.06 if window_x < 0 else 0.06
        cy = (y0 + y1) / 2
        box(bm, tags, (x, cy - 0.8, 1.0), (x + out, cy + 0.8, 1.95), "glass")
        box(bm, tags, (x, cy - 0.9, 0.92), (x + out * 1.6, cy + 0.9, 1.0), "timber-dark")


def base_station(gauge, lod=0):
    """Drive station: platform, portal and canopy, motor and gearbox on the girder, machine house behind,
    operator hut beside the loading area, loading area with the load line and a fence."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    _platform(bm, tags, -(r + 3.0), r + 5.2, -(r + 10.4), 5.0)
    _portal(bm, tags, gauge, -1, lod)
    # Drive behind the canopy, on a bed over the portal: right-angle gearbox, then the electric motor, with the
    # drive shaft forward along the girder to the wheel shaft.
    ym = -(r + 1.6)
    box(bm, tags, (-1.0, ym - 3.0, 4.55), (1.0, ym + 0.2, 4.75), STEEL)
    for x in (-0.9, 0.9):
        beam(bm, tags, (x, ym - 2.8, 0.0), (x, ym - 2.8, 4.55), 0.22 if lod == 0 else 0.3, STEEL)
    box(bm, tags, (-0.6, ym - 0.9, 4.75), (0.6, ym + 0.1, 5.45), "motor-green")
    cylinder(bm, tags, (0, 0, 5.1), "y", 0.36, ym - 0.9, ym - 2.7, 12 if lod == 0 else 4, "motor-green", caps=lod == 0)
    if lod == 0:
        for i in range(6):
            y = ym - 1.1 - 0.25 * i
            cylinder(bm, tags, (0, 0, 5.1), "y", 0.41, y - 0.05, y, 12, "steel", caps=False)
        cylinder(bm, tags, (0, 0, 5.1), "y", 0.1, ym + 0.1, -0.2, 6, "steel", caps=False)
        box(bm, tags, (-0.3, -0.35, 4.75), (0.3, 0.35, 5.3), "motor-green")
        # Station lamps on the loading side and a wind gauge on the canopy.
        for y in (-1.0, 4.4):
            beam(bm, tags, (r + 2.0, y, 0.0), (r + 2.0, y, 4.2), 0.1, "galvanised")
            box(bm, tags, (r + 1.7, y - 0.15, 4.2), (r + 2.1, y + 0.15, 4.4), "window")
        beam(bm, tags, (0, 0, 6.5), (0, 0, 8.0), 0.06, "galvanised")
        cylinder(bm, tags, (0, 0, 0), "z", 0.25, 8.0, 8.08, 6, "galvanised")
    # Machine house behind the portal.
    y0, y1 = -(r + 10.0), -(r + 5.0)
    box(bm, tags, (-2.4, y0, 0.0), (2.4, y1, 3.2), "plaster")
    _gable(bm, tags, -2.4, 2.4, y0, y1, 3.2, pitch_deg=28.0, over=0.35, along="y")
    if lod == 0:
        for y in (y0 + 1.2, y1 - 1.2):
            box(bm, tags, (2.4, y - 0.6, 1.4), (2.46, y + 0.6, 2.4), "glass")
        box(bm, tags, (-0.7, y1, 0.0), (0.7, y1 + 0.06, 2.4), "timber-dark")
    # Loading area on the up side, with the load line 3 m past the wheel tangent and a short fence.
    box(bm, tags, (r - 1.4, -0.8, 0.0), (r + 1.4, 4.6, 0.01), "rubber")
    if lod == 0:
        box(bm, tags, (r - 1.4, LOAD_LINE - 0.06, 0.01), (r + 1.4, LOAD_LINE + 0.06, 0.02), "lift-yellow")
        for y in (-0.8, 1.9, 4.6):
            beam(bm, tags, (r + 1.6, y, 0.0), (r + 1.6, y, 1.0), 0.08, "galvanised")
        beam(bm, tags, (r + 1.6, -0.8, 1.0), (r + 1.6, 4.6, 1.0), 0.07, "galvanised")
        beam(bm, tags, (-(r + 1.6), -1.5, 1.0), (-(r + 1.6), 4.0, 1.0), 0.07, "galvanised")
        for y in (-1.5, 4.0):
            beam(bm, tags, (-(r + 1.6), y, 0.0), (-(r + 1.6), y, 1.0), 0.08, "galvanised")
    _hut(bm, tags, r + 2.2, r + 4.8, -0.6, 2.4, -1, lod)
    return bm, tags


def top_station(gauge, lod=0):
    """Return station: platform, portal and canopy, the counterweight tower behind, operator hut on the down side
    and the unloading ramp on the up side, its top edge 4 m before the wheel tangent, sloping away from the line."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    _platform(bm, tags, -(r + 5.2), r + 1.4, -7.5, r + 6.5)
    _portal(bm, tags, gauge, 1, lod)
    if lod == 0:
        box(bm, tags, (-0.45, -0.45, 4.85), (0.45, 0.45, 5.25), STEEL)  # bearing housing
    # Counterweight tower: four posts, braces, a concrete weight on its rail and a sheave on top.
    ya, yb = r + 2.2, r + 4.6
    height = 9.0
    if lod == 0:
        for x in (-1.0, 1.0):
            for y in (ya, yb):
                beam(bm, tags, (x, y, 0.0), (x, y, height), 0.2, STEEL)
        for z0, z1 in ((0.3, 3.0), (3.0, 6.0), (6.0, height)):
            for x in (-1.0, 1.0):
                beam(bm, tags, (x, ya, z0), (x, yb, z1), 0.1, STEEL)
            beam(bm, tags, (-1.0, yb, z0), (1.0, yb, z1), 0.1, STEEL)
            beam(bm, tags, (1.0, ya, z1), (-1.0, ya, z0), 0.1, STEEL)
        box(bm, tags, (-1.15, ya - 0.15, height), (1.15, yb + 0.15, height + 0.25), STEEL)
    else:
        # Far away the lattice reads as a dark open frame: two side panels.
        for x in (-1.0, 1.0):
            box(bm, tags, (x - 0.1, ya, 0.0), (x + 0.1, yb, height + 0.25), STEEL)
    box(bm, tags, (-0.8, ya + 0.25, 3.2), (0.8, yb - 0.25, 5.8), WEIGHT)
    if lod == 0:
        cylinder(bm, tags, (0, (ya + yb) / 2, height + 0.75), "x", 0.5, -0.12, 0.12, 12, "galvanised")
        beam(bm, tags, (0, (ya + yb) / 2, height + 0.25), (0, (ya + yb) / 2, height + 0.6), 0.12, STEEL)
        cylinder(bm, tags, (0, (ya + yb) / 2, 0), "z", 0.03, 5.8, height + 0.25, 4, "rubber", caps=False)
    # Unloading ramp: a deck under the up cable up to its top edge, then sloping down away from the line (+X).
    edge = -UNLOAD_BEFORE
    box(bm, tags, (r - 1.4, edge - 3.5, -0.6), (r + 1.4, edge, 0.0), "snow-shade")
    _wedge(bm, tags, r + 1.4, r + 6.5, edge - 3.5, edge + 0.5, -1.6, 0.0, -1.2, "snow-shade")
    if lod == 0:
        box(bm, tags, (r - 1.4, edge - 0.06, 0.0), (r + 1.4, edge + 0.06, 0.02), "lift-yellow")
        for y in (edge - 3.3, edge + 0.3):
            beam(bm, tags, (-(r + 1.6), y, 0.0), (-(r + 1.6), y, 4.2), 0.1, "galvanised")
            box(bm, tags, (-(r + 1.9), y - 0.15, 4.2), (-(r + 1.5), y + 0.15, 4.4), "window")
    _hut(bm, tags, -(r + 4.8), -(r + 2.2), -3.2, -0.2, 1, lod)
    return bm, tags


# --- towers -----------------------------------------------------------------------------------------------------


def tower_foundation(lod=0):
    """Concrete foundation with a steel base flange; stands on the ground at the mast axis (reaches 1 m below)."""
    bm, tags = bmesh.new(), {}
    box(bm, tags, (-0.85, -0.85, -1.0), (0.85, 0.85, 0.5), "concrete")
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.48, 0.5, 0.62, 8, STEEL)
    return bm, tags


def tower_mast_segment(lod=0):
    """A 1 m piece of the mast tube with the ladder (rails and three rungs, 0.33 m apart) on its -Y side; stacked,
    never scaled, so the rungs keep their spacing on every tower height."""
    bm, tags = bmesh.new(), {}
    cylinder(bm, tags, (0, 0, 0), "z", 0.32, 0.0, 1.0, 8 if lod == 0 else 4, STEEL, caps=False, phase=math.pi / 8)
    if lod == 0:
        y = -0.52
        for x in (-0.2, 0.2):
            _quad(bm, tags, [(x - 0.025, y, 0.0), (x + 0.025, y, 0.0), (x + 0.025, y, 1.0), (x - 0.025, y, 1.0)], "galvanised", two_sided=True)
        for i in range(3):
            z = 0.17 + i / 3.0
            _quad(bm, tags, [(-0.2, y, z - 0.02), (0.2, y, z - 0.02), (0.2, y, z + 0.02), (-0.2, y, z + 0.02)], "galvanised")
    return bm, tags


def tower_head(gauge, compression, lod=0):
    """Crossarm with a sheave train under (support) or over (compression) each cable at x = +-gauge/2, a catwalk,
    and the post down to the mast socket at z = -HEAD_OFFSET. Pivot = cable point."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    arm = -1.1 if not compression else 1.1
    cylinder(bm, tags, (0, 0, 0), "z", 0.3, -HEAD_OFFSET, arm + 0.15, 8 if lod == 0 else 4, STEEL, caps=lod == 0, phase=math.pi / 8)
    beam(bm, tags, (-(r + 0.5), 0, arm), (r + 0.5, 0, arm), 0.32, STEEL, 0.38)
    sheave_z = -0.2 if not compression else 0.2
    rocker_z = -0.45 if not compression else 0.45
    sheaves = 4 if lod == 0 else 0
    for side in (-1, 1):
        x = side * r
        beam(bm, tags, (x, 0, arm), (x, 0, rocker_z), 0.18, STEEL)
        if lod == 0:
            beam(bm, tags, (x, -1.05, rocker_z), (x, 1.05, rocker_z), 0.16, STEEL, 0.2)
        for i in range(sheaves):
            y = -0.78 + 0.52 * i
            cylinder(bm, tags, (0, y, sheave_z), "x", 0.2, x - 0.07, x + 0.07, 6, "rubber", phase=math.pi / 6)
        if lod > 0:
            box(bm, tags, (x - 0.08, -0.9, sheave_z - 0.2), (x + 0.08, 0.9, sheave_z + 0.2), "rubber")
    if lod == 0:
        # Catwalk along the crossarm, under the cable on both heads.
        cz = -1.3 if not compression else -0.9
        box(bm, tags, (-(r + 0.4), -0.75, cz - 0.05), (r + 0.4, -0.25, cz), "galvanised")
        if compression:
            beam(bm, tags, (0, -0.25, cz), (0, -0.25, arm), 0.1, STEEL)
    return bm, tags


# --- chairs -----------------------------------------------------------------------------------------------------


def sitting_points(width, seats):
    """Middle of each place on the seat surface, in the chair frame (grip at the origin, facing +Y)."""
    return [(-width / 2 + width / seats * (i + 0.5), 0.02, -GRIP_TO_SEAT) for i in range(seats)]


def chair(width, seats, bar_down, lod=0):
    """Grip, hanger, seat and backrest with one cushion per place, armrests, and the restraint bar with its
    footrest up (raised above the backrest) or down (in front of the seat at lap height, footrest below)."""
    bm, tags = bmesh.new(), {}
    s = -GRIP_TO_SEAT
    half = width / 2
    if lod > 0:
        # Far away: one hanger, one seat, one backrest and the bar.
        beam(bm, tags, (0, 0, 0.05), (0, -0.4, s + 0.6), 0.1, STEEL)
        box(bm, tags, (-half, -0.26, s - 0.09), (half, 0.28, s), CUSHION)
        box(bm, tags, (-half, -0.44, s), (half, -0.32, s + 0.6), CUSHION)
        bar = (0.42, s + 0.38) if bar_down else (-0.3, s + 1.3)
        beam(bm, tags, (-half, bar[0], bar[1]), (half, bar[0], bar[1]), 0.07, STEEL)
        return bm, tags
    box(bm, tags, (-0.1, -0.22, -0.32), (0.1, 0.22, 0.08), "galvanised")          # grip on the cable
    beam(bm, tags, (0, 0, -0.32), (0, -0.05, s + 0.95), 0.09, STEEL)             # hanger
    beam(bm, tags, (0, -0.05, s + 0.95), (0, -0.42, s + 0.55), 0.09, STEEL)
    beam(bm, tags, (-half, -0.42, s + 0.55), (half, -0.42, s + 0.55), 0.08, STEEL)  # frame behind the backrest
    gap = 0.04
    place = width / seats
    for i in range(seats):
        x0 = -half + place * i + gap / 2
        x1 = x0 + place - gap
        box(bm, tags, (x0, -0.26, s - 0.09), (x1, 0.28, s), CUSHION)
        hexa(bm, tags, [(x0, -0.3, s), (x1, -0.3, s), (x1, -0.36, s), (x0, -0.36, s),
                        (x0, -0.38, s + 0.62), (x1, -0.38, s + 0.62), (x1, -0.44, s + 0.62), (x0, -0.44, s + 0.62)], CUSHION)
    for x in (-half - 0.04, half + 0.04):
        beam(bm, tags, (x, -0.42, s + 0.55), (x, 0.25, s + 0.25), 0.06, STEEL)
    pivot_z = s + 0.55
    if bar_down:
        bar = (0.42, s + 0.38)
        foot = (0.55, s - 0.42)
    else:
        bar = (-0.3, s + 1.3)
        foot = (-0.05, s + 1.6)
    for x in (-half - 0.04, half + 0.04):
        beam(bm, tags, (x, -0.42, pivot_z), (x, bar[0], bar[1]), 0.05, STEEL)
    beam(bm, tags, (-half - 0.04, bar[0], bar[1]), (half + 0.04, bar[0], bar[1]), 0.05, STEEL)
    beam(bm, tags, (0, bar[0], bar[1]), (0, foot[0], foot[1]), 0.05, STEEL)
    beam(bm, tags, (-half * 0.8, foot[0], foot[1]), (half * 0.8, foot[0], foot[1]), 0.06, STEEL)
    return bm, tags
