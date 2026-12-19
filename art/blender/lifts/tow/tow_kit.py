"""Tow lift kit at the look-and-feel detail level (game-art-detail-tow-lifts design D1-D3, D6-D9; look-and-feel §7.2):
stations, pole pieces and carriers for the Button lift and the T-bar, on the foundation's detail kit (`dk`) and the
shared lift-station kit (`lsk`). Only what is tow-specific lives here: the bullwheel and its drive frame, the
station layouts, the rope tension weight, the pole pieces and the carriers.

Run inside Blender with art/blender, art/blender/lifts and art/blender/lifts/tow on sys.path. Every part function
returns a detail-kit bmesh (stations also the bmesh of their number quads); `build_tow.py` finishes, bakes and
exports them.

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  4.5 m and a groove diameter equal to the gauge (rim 6 cm beyond the groove), so the cables leave it at x = +-g/2.
- Pole pieces: Foundation and Mast stand on the ground at the mast axis; Mast is a 1 m unit tube scaled in height
  at assembly to (pole height - HEAD_DROP), its -Y faces on the `ladder` detail kind (the game rescales their
  Detail v by the mast height, design D3); Head's pivot is the cable point, with the sheave tops at z = 0 and the
  sheave trains at x = +-gauge/2, and the pole's number plate on its post.
- Carriers: pivot at the cable clamp, hanging along -Z. Runtime pieces: CarrierHead (clamp and spring box),
  CarrierRod (rod or cord, 1 m long, scaled), CarrierEnd (disc or bar, pivot at its top). CarrierEmpty and
  CarrierRidden are the assembled poses.
"""
import math

import bmesh
from mathutils import Vector

import detail_kit as dk
import lift_station_kit as lsk

WHEEL_HEIGHT = 4.5          # cable groove above the ground (m)
HEAD_DROP = 1.0             # Head reaches 1 m below the cable point; the mast ends there
SPRING_BOX_BOTTOM = 0.75    # carrier head reaches this far below the cable
CABLE_CLEARANCE_REF = 6.0   # ridden pose reference: 6 m cable
RIDER_HEIGHT = 0.75         # ridden disc or bar above the ground (spec 0.6-0.9 m)
EMPTY_DROP = 1.5            # empty disc or bar below the cable (design ~1.5 m)

TYPES = {
    "Button": {"gauge": 2.5, "colour": "lift-yellow"},
    "TBar": {"gauge": 3.2, "colour": "lift-orange"},
}

GALV = lsk.GALV
STEEL = lsk.STEEL
RUBBER = lsk.RUBBER
MOTOR = ("motor-green", "metal")
HOUSING = ("slate", "metal")


def paint(colour):
    return (colour, "metal")


# --- stations ---------------------------------------------------------------------------------------------------


def bullwheel(gauge, colour, lod=0):
    """The turning bullwheel (its own part, so the lift view can spin it): a bevelled rim with the cable groove at
    radius gauge/2 (the rim's outer edge 6 cm beyond it), a hub and spokes. Pivot on the ground under the axis."""
    bm = dk.new_bmesh()
    r = gauge / 2
    seg = 24 if lod == 0 else 10
    h = WHEEL_HEIGHT
    if lod == 0:
        rim = [(r - 0.14, -0.13), (r + 0.04, -0.13), (r + 0.06, -0.11), (r + 0.06, -0.05), (r, 0.0),
               (r + 0.06, 0.05), (r + 0.06, 0.11), (r + 0.04, 0.13), (r - 0.14, 0.13)]
    else:
        rim = [(r - 0.14, -0.13), (r + 0.06, -0.13), (r + 0.06, 0.13), (r - 0.14, 0.13)]
    lsk.lathe(bm, (0, 0, h), "z", rim, seg, GALV)
    if lod == 0:
        lsk.lathe(bm, (0, 0, h), "z", [(0.0, -0.22), (0.3, -0.22), (0.32, -0.2), (0.32, 0.2), (0.3, 0.22), (0.0, 0.22)],
                  12, STEEL)
        for i in range(12):
            a = 2 * math.pi * i / 12
            d = Vector((math.cos(a), math.sin(a), 0))
            lsk.frame_member(bm, Vector((0, 0, h)) + d * 0.3, Vector((0, 0, h)) + d * (r - 0.13), 0.1, 0.16,
                             paint(colour), seams=None)
    else:
        for a in (0.0, math.pi / 2):
            d = Vector((math.cos(a), math.sin(a), 0)) * (r - 0.13)
            dk.beam(bm, Vector((0, 0, h)) - d, Vector((0, 0, h)) + d, 0.14, 0.18, paint(colour))
    return bm


def drive(bm, gauge, colour, behind, lod=0):
    """Shaft, gearbox housing, electric motor and the A-frame portal holding the bullwheel, on a concrete block.
    `behind` is -1 (base: frame on the downhill side) or +1 (top: frame on the uphill side)."""
    b = behind
    pc = paint(colour)
    fy = b * 2.75
    # concrete block under the portal's feet
    lsk.concrete_base(bm, (-1.6, fy - 0.55, 0.25), (1.6, fy + 0.55, 0.6), plinth_h=0.12, lod=lod)
    if lod == 0:
        lsk.lathe(bm, (0, 0, 0), "z", [(0.0, WHEEL_HEIGHT + 0.22), (0.13, WHEEL_HEIGHT + 0.22), (0.13, 5.15),
                                       (0.0, 5.15)], 8, STEEL)
    lsk.housing(bm, (-0.5, -0.5, 5.15), (0.5, 0.5, 5.85), HOUSING, seams_along="x", every=0.5, lod=lod)
    # electric motor lying along the line behind the gearbox, with cooling ribs, a fan cowl and a terminal box
    m0, m1 = sorted((b * 0.5, b * 2.05))
    mz = 5.5
    if lod == 0:
        prof = [(0.0, m0)]
        y = m0
        prof.append((0.46, m0))
        for k in range(5):
            yc = m0 + (m1 - m0) * (0.15 + 0.17 * k)
            prof += [(0.46, yc - 0.04), (0.52, yc - 0.04), (0.52, yc + 0.04), (0.46, yc + 0.04)]
        prof += [(0.46, m1), (0.0, m1)]
        # the lathe wants a counter-clockwise (radius, height) loop: radius out along the bottom, up the outside
        lsk.lathe(bm, (0, 0, mz), "y", [(rr, hh) for rr, hh in prof], 16, MOTOR)
        cowl_y0, cowl_y1 = (m1, m1 + 0.25) if b > 0 else (m0 - 0.25, m0)
        lsk.lathe(bm, (0, 0, mz), "y", [(0.0, cowl_y0), (0.32, cowl_y0), (0.32, cowl_y1), (0.0, cowl_y1)], 12, HOUSING)
        tb = (m0 + m1) / 2
        lsk.housing(bm, (0.42, tb - 0.2, mz - 0.15), (0.62, tb + 0.2, mz + 0.2), HOUSING, lod=lod)
        dk.cbox(bm, (-0.5, m0, mz - 0.62), (0.5, m1, mz - 0.46), STEEL, c=0.01)
    else:
        lsk.lathe(bm, (0, 0, mz), "y", [(0.0, m0), (0.46, m0), (0.46, m1), (0.0, m1)], 6, MOTOR)
    # A-frame portal behind the drive, a boom over the gearbox and a hanger down to it
    top_z = 6.55
    for sx in (-1, 1):
        lsk.frame_member(bm, (sx * 1.4, fy, 0.6), (sx * 0.28, fy, top_z), 0.3, 0.3, pc, up=(0, 1, 0), lod=lod)
    lsk.frame_member(bm, (0, fy, top_z - 0.2), (0, -b * 0.15, top_z - 0.2), 0.38, 0.38, pc, lod=lod)
    lsk.frame_member(bm, (0, 0, top_z - 0.4), (0, 0, 5.85), 0.26, 0.26, pc, up=(0, 1, 0), seams=None, lod=lod)
    if lod == 0:
        lsk.frame_member(bm, (-1.05, fy, 2.4), (1.05, fy, 2.4), 0.2, 0.2, pc, seams=None)
        lsk.frame_member(bm, (0, fy, 3.6), (0, b * 1.0, top_z - 0.35), 0.2, 0.2, pc, up=(1, 0, 0), seams=None)
        lsk.frame_member(bm, (-0.75, fy, 4.6), (0.75, fy, 4.6), 0.14, 0.14, pc, seams=None)
        # service platform with a railing beside the motor, and its ladder up the portal leg
        dk.cbox(bm, (-1.25, m0, 4.92), (-0.55, m1, 5.0), GALV, c=0.005)
        for y in (m0, m1):
            dk.beam(bm, (-1.22, y, 5.0), (-1.22, y, 6.0), 0.05, 0.05, pc)
        dk.beam(bm, (-1.22, m0, 6.0), (-1.22, m1, 6.0), 0.05, 0.05, pc)
        dk.beam(bm, (-1.22, m0, 5.5), (-1.22, m1, 5.5), 0.04, 0.04, pc)


def base_station(gauge, colour, lod=0):
    """Base station (design D2): concrete pad and drive block, the drive with its portal, the operator hut on its
    plinth with steps, a timber start ramp with its railing at the loading point under the up cable, a short maze
    of three lanes in front of it and the lift sign at the maze. Returns (body, sign) bmeshes."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    n0 = len(bm.faces)
    dk.gbox(bm, (-3.6, -5.8, 0.0), (4.6, 3.8, 0.25), lsk.CONCRETE, step=None if lod else dk.GRID_STEP, skip=("-z",))
    drive(bm, gauge, colour, -1, lod)
    # operator hut beside the up side, door and window towards the maze and the loading point
    z0 = lsk.concrete_base(bm, (1.8, -5.63, 0.25), (4.5, -3.1, 0.55), plinth_h=0.12, steps=[("back", 3.7, 1.1)], lod=lod)
    lsk.snow_tops(bm, n0)          # pad, steps and the frame tops collect snow (§4.4); ramp and maze stay clear
    lsk.operator_hut(bm, 1.9, 4.4, -5.53, -3.2, z0, wall_h=2.3, door_side="back", windows=("back", "left"), over=0.3,
                     snow_seed=11, lod=lod)
    # start ramp under the up cable: the deck falls gently towards the line so riders slide off
    lsk.ramp(bm, (r + 0.1, 0.15), (r + 0.1, 3.8), 2.0, 0.45, 0.32, rails=("right",), lod=lod)
    if lod == 0:
        dk.cbox(bm, (r - 0.8, 1.2, 0.0), (r + 1.0, 1.32, 0.42), RUBBER)    # rubber loading line on the deck
    lsk.maze(bm, 1.8, 4.5, -2.75, 3, lane_w=0.88, lod=lod)
    if lod == 0:
        lsk.lift_sign(bm, sign, 3.65, 0.25, lod=lod)
    else:
        dk.cbox(bm, (3.15, 0.25, 1.6), (4.15, 0.3, 2.3), lsk.SIGN_BOARD)
    lsk.unlit(bm)
    return bm, sign


def tension_weight(bm, x0, y0, lod=0):
    """The rope tension weight: a stack of concrete blocks hanging in a steel guide frame (corner posts, top beams,
    a pulley) on its own footing, the rope from the weight over the pulley towards the bullwheel frame."""
    x1, y1 = x0 + 1.0, y0 + 1.0
    top = 4.0
    lsk.concrete_base(bm, (x0 - 0.1, y0 - 0.1, 0.25), (x1 + 0.1, y1 + 0.1, 0.45), plinth=0.0, lod=lod)
    for x in (x0, x1):
        for y in (y0, y1):
            dk.beam(bm, (x, y, 0.45), (x, y, top), 0.12, 0.12, STEEL, c=0.01, lod=lod)
    for y in (y0, y1):
        dk.beam(bm, (x0, y, top), (x1, y, top), 0.12, 0.12, STEEL, c=0.01, lod=lod)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    dk.beam(bm, (cx, y0, top + 0.1), (cx, y1, top + 0.1), 0.14, 0.14, STEEL, lod=lod)
    for k in range(3):
        z = 1.0 + 0.42 * k
        dk.cbox(bm, (x0 + 0.15, y0 + 0.15, z), (x1 - 0.15, y1 - 0.15, z + 0.4), lsk.CONCRETE, c=0.02, lod=lod)
    if lod == 0:
        lsk.lathe(bm, (cx, cy, top + 0.35), "y", [(0.0, -0.05), (0.22, -0.05), (0.22, 0.05), (0.0, 0.05)], 12, GALV)
        dk.tube(bm, [(cx, cy, 2.26), (cx, cy, top + 0.15)], 0.025, ("rubber", "plain"), sides=6)
        # the rope's coil hanging from the guide frame and the rope on towards the wheel frame
        dk.tube(bm, [(cx + 0.2, cy, top + 0.5), (-0.45, cy * 0.4 + 0.6, 5.1)], 0.025, ("rubber", "plain"), sides=6)
        for k in range(3):
            lsk.lathe(bm, (x0 - 0.06, cy, 2.9 - 0.06 * k), "x",
                      [(0.18, -0.025), (0.23, -0.025), (0.23, 0.025), (0.18, 0.025)], 10, ("rubber", "plain"))


def top_station(gauge, colour, lod=0):
    """Top station (design D2): pad and drive block, the drive with its portal, the operator hut on its plinth with
    steps, an exit ramp with a railing sloping away from the up side, and the rope tension weight. Returns (body,
    sign); the top station has no sign, so `sign` stays empty."""
    bm, sign = dk.new_bmesh(), dk.new_bmesh()
    r = gauge / 2
    n0 = len(bm.faces)
    dk.gbox(bm, (-3.8, -3.9, 0.0), (3.8, 4.8, 0.25), lsk.CONCRETE, step=None if lod else dk.GRID_STEP, skip=("-z",))
    drive(bm, gauge, colour, 1, lod)
    z0 = lsk.concrete_base(bm, (-3.7, 1.8, 0.25), (-1.9, 4.2, 0.55), plinth_h=0.12, steps=[("front", -2.8, 1.0)],
                           lod=lod)
    lsk.snow_tops(bm, n0)
    lsk.operator_hut(bm, -3.6, -2.0, 1.9, 4.1, z0, wall_h=2.2, door_side="front", windows=("right",), over=0.3,
                     snow_seed=23, lod=lod)
    # exit ramp: riders let go before the wheel and slide off to the outside (+X)
    lsk.ramp(bm, (r - 0.5, -2.2), (3.6, -2.2), 2.8, 0.6, 0.27, rails=("left",), lod=lod)
    n1 = len(bm.faces)
    tension_weight(bm, -3.4, -1.3, lod)
    lsk.snow_tops(bm, n1)
    lsk.unlit(bm)
    return bm, sign


# --- pole pieces ------------------------------------------------------------------------------------------------


def pole_foundation(lod=0):
    """A tapered concrete foundation with the mast's bolted flange (LOD1: the frustum only)."""
    bm = dk.new_bmesh()
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, -0.2), (0.85, -0.2), (0.64, 0.45), (0.0, 0.45)], 4, lsk.CONCRETE,
              phase=math.pi / 4)
    if lod == 0:
        lsk.lathe(bm, (0, 0, 0), "z", [(0.0, 0.45), (0.3, 0.45), (0.3, 0.5), (0.0, 0.5)], 12, GALV)
        for i in range(8):
            a = 2 * math.pi * (i + 0.5) / 8
            c = Vector((0.25 * math.cos(a), 0.25 * math.sin(a), 0.5))
            dk.cbox(bm, c - Vector((0.025, 0.025, 0.0)), c + Vector((0.025, 0.025, 0.05)), STEEL, c=0.0)
    return bm


def pole_mast(colour, lod=0):
    """The 1 m unit tube, scaled in height at assembly. On LOD0 its three -Y faces carry the `ladder` detail strip
    (rails at x = +-0.1 m, rungs every 30 cm once the game has rescaled the Detail v by the mast height)."""
    bm = dk.new_bmesh()
    seg = 12 if lod == 0 else 4
    faces = lsk.lathe(bm, (0, 0, 0), "z", [(0.0, 0.0), (0.17, 0.0), (0.17, 1.0), (0.0, 1.0)], seg, paint(colour),
                      phase=0.0 if lod == 0 else math.pi / 4)
    if lod == 0:
        for f in faces:
            f.normal_update()
            if f.normal.y < -0.6 and abs(f.normal.z) < 0.1:
                dk.set_tag(bm, f, (colour, "ladder"))
    return bm


def pole_head(gauge, colour, lod=0, plate=None):
    """Head post, crossarm and a sheave train under each cable (sheave tops at z = 0): side plates and four
    wheels per train, a catwalk with its rail, and the pole's number plate on the post facing down the line (its
    digit quads into `plate`, default the head itself). LOD1: post, crossarm and both trains as boxes."""
    bm = dk.new_bmesh()
    r = gauge / 2
    pc = paint(colour)
    lsk.frame_member(bm, (-(r + 0.45), 0, -0.64), (r + 0.45, 0, -0.64), 0.26, 0.28, pc, up=(0, 0, 1), seams=None, lod=lod)
    lsk.housing(bm, (-0.2, -0.2, -HEAD_DROP), (0.2, 0.2, -0.5), pc, lod=lod)
    for sx in (-1, 1):
        x = sx * r
        if lod == 0:
            dk.beam(bm, (x, 0, -0.78), (x, 0, -0.5), 0.12, 0.12, pc)          # hanger from the crossarm
            for side in (-1, 1):
                dk.cbox(bm, (x + side * 0.07 - 0.012, -0.78, -0.45), (x + side * 0.07 + 0.012, 0.78, -0.12), GALV, c=0.0)
            dk.cbox(bm, (x - 0.08, -0.6, -0.5), (x + 0.08, 0.6, -0.45), GALV, c=0.0)
            for y in (-0.57, -0.19, 0.19, 0.57):
                outer = abs(y) > 0.5
                lsk.lathe(bm, (x, y, -0.14), "x", [(0.0, -0.05), (0.14, -0.05), (0.14, 0.05), (0.0, 0.05)],
                          10 if outer else 6, RUBBER)
                if outer:
                    lsk.lathe(bm, (x, y, -0.14), "x", [(0.0, -0.065), (0.05, -0.065), (0.05, 0.065), (0.0, 0.065)], 6,
                              GALV)
        else:
            dk.cbox(bm, (x - 0.08, -0.75, -0.6), (x + 0.08, 0.75, 0.0), RUBBER)
    if lod == 0:
        dk.cbox(bm, (-(r + 0.3), 0.15, -0.84), (r + 0.3, 0.6, -0.78), GALV, c=0.0)
        for x in (-(r + 0.3), r + 0.3):
            dk.beam(bm, (x, 0.58, -0.78), (x, 0.58, -0.15), 0.04, 0.04, pc)
        dk.beam(bm, (-(r + 0.3), 0.58, -0.18), (r + 0.3, 0.58, -0.18), 0.04, 0.04, pc)
        lsk.number_plate(bm, plate if plate is not None else bm, 0.0, -0.215, -0.92, height=0.15)
    return bm


# --- carriers ---------------------------------------------------------------------------------------------------


def carrier_head(kind, colour, lod=0):
    """Cable clamp and spring box, from the clamp (z = 0) down to SPRING_BOX_BOTTOM."""
    bm = dk.new_bmesh()
    pc = paint(colour)
    if lod > 0:
        dk.cbox(bm, (-0.1, -0.12, -SPRING_BOX_BOTTOM), (0.1, 0.12, 0.05), pc, c=0.0)
        return bm
    dk.cbox(bm, (-0.06, -0.16, -0.1), (0.06, 0.16, 0.05), STEEL, c=0.0)               # clamp jaws
    dk.cbox(bm, (-0.07, -0.05, 0.0), (0.07, 0.05, 0.06), STEEL, c=0.0)
    dk.beam(bm, (0, 0, -0.1), (0, 0, -0.22), 0.05, 0.05, STEEL)
    if kind == "Button":
        lsk.lathe(bm, (0, 0, 0), "z", [(0.0, -SPRING_BOX_BOTTOM), (0.11, -SPRING_BOX_BOTTOM), (0.11, -0.22),
                                       (0.0, -0.22)], 8, pc)
    else:
        dk.cbox(bm, (-0.13, -0.11, -SPRING_BOX_BOTTOM), (0.13, 0.11, -0.22), pc, c=0.0)   # spring box with the reel
        lsk.lathe(bm, (0, 0, -0.48), "x", [(0.0, 0.13), (0.08, 0.13), (0.08, 0.16), (0.0, 0.16)], 8, STEEL)
    return bm


def carrier_rod(kind, lod=0):
    """The telescopic rod (Button) or cord (T-bar), 1 m long from z = 0 down to -1, scaled at runtime."""
    bm = dk.new_bmesh()
    r, tag = (0.024, GALV) if kind == "Button" else (0.012, RUBBER)
    if lod > 0:
        # Far away: an open three-sided tube (the head and end hide its ends); keeps 2,220 carriers in budget.
        dk.tube(bm, [(0, 0, 0), (0, 0, -1.0)], r, tag, sides=3, caps=False)
        return bm
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, -1.0), (r, -1.0), (r, 0.0), (0.0, 0.0)], 5 if kind == "Button" else 4, tag)
    return bm


def carrier_end(kind, colour, lod=0):
    """Button: a 0.31 m disc with a dark rubber edge. T-bar: an anchor bar 1.0 m wide with a seat pad each side,
    the pads edged in rubber. Pivot at the top."""
    bm = dk.new_bmesh()
    pc = paint(colour)
    if kind == "Button":
        if lod == 0:
            dk.cbox(bm, (-0.03, -0.03, -0.06), (0.03, 0.03, 0.0), STEEL, c=0.0)
            lsk.lathe(bm, (0, 0, 0), "z", [(0.0, -0.105), (0.13, -0.105), (0.13, -0.065), (0.0, -0.065)], 8, pc)
            lsk.lathe(bm, (0, 0, 0), "z", [(0.125, -0.11), (0.155, -0.085), (0.125, -0.06)], 8, RUBBER)  # rubber edge
        else:
            dk.cbox(bm, (-0.15, -0.15, -0.11), (0.15, 0.15, -0.06), pc, c=0.0)
        return bm
    if lod == 0:
        dk.cbox(bm, (-0.03, -0.03, -0.45), (0.03, 0.03, 0.0), pc, c=0.0)
        dk.cbox(bm, (-0.5, -0.04, -0.53), (0.5, 0.04, -0.45), pc, c=0.0)
        for sx in (-1, 1):
            x0, x1 = sorted((sx * 0.1, sx * 0.42))
            dk.cbox(bm, (x0, -0.08, -0.6), (x1, 0.05, -0.53), pc, c=0.0)               # seat pad
            dk.cbox(bm, (x0 - 0.01, -0.09, -0.615), (x1 + 0.01, 0.06, -0.595), RUBBER, c=0.0)  # its rubber edge
            dk.cbox(bm, (sx * 0.5 - 0.03, -0.04, -0.62), (sx * 0.5 + 0.03, 0.04, -0.45), RUBBER, c=0.0)
    else:
        dk.cbox(bm, (-0.5, -0.04, -0.55), (0.5, 0.04, -0.45), pc, c=0.0)
        dk.tube(bm, [(0, 0, 0), (0, 0, -0.45)], 0.03, pc, sides=3, caps=False)
    return bm


def end_drop(kind):
    """How far below its pivot the disc or bar's riding point is (the disc centre / the bar)."""
    return 0.085 if kind == "Button" else 0.5


def merge(parts):
    """Joins several detail-kit bmeshes into one (tags follow), freeing the parts."""
    out = dk.new_bmesh()
    for src in parts:
        tmp = bpy_mesh_from(src)
        out.from_mesh(tmp)
        import bpy
        bpy.data.meshes.remove(tmp)
    return out


def bpy_mesh_from(bm):
    import bpy
    me = bpy.data.meshes.new("_tow_merge")
    bm.to_mesh(me)
    bm.free()
    return me


def carrier_pose(kind, colour, ridden, lod=0):
    """Head + rod/cord + end, assembled for the empty or ridden pose (rod scaled along Z)."""
    head = carrier_head(kind, colour, lod)
    rod = carrier_rod(kind, lod)
    end = carrier_end(kind, colour, lod)
    target = -(CABLE_CLEARANCE_REF - RIDER_HEIGHT) if ridden else -EMPTY_DROP
    end_top = target + end_drop(kind)
    rod_len = -SPRING_BOX_BOTTOM - end_top
    bmesh.ops.scale(rod, vec=(1, 1, rod_len), verts=rod.verts)
    bmesh.ops.translate(rod, vec=(0, 0, -SPRING_BOX_BOTTOM), verts=rod.verts)
    bmesh.ops.translate(end, vec=(0, 0, end_top), verts=end.verts)
    return merge([head, rod, end])
