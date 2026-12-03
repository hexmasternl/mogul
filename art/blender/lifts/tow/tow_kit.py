"""Tow lift kit (assets-tow-lifts design §6): stations, pole pieces and carriers for the Button lift and the T-bar.

Run inside Blender with art/blender and art/blender/lifts/tow on sys.path. Every part function adds faces to a
bmesh and records each face's look in `tags` (a palette swatch name, or ROOF for the snow-collecting roof slot).

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the ground under the bullwheel axis. The bullwheel is horizontal with its cable groove at
  4.5 m and a diameter equal to the gauge, so the cables leave it at x = +-gauge/2.
- Pole pieces: Foundation and Mast stand on the ground at the mast axis; Mast is a 1 m unit tube scaled in height
  at assembly to (pole height - HEAD_DROP); Head's pivot is the cable point, with the sheave tops at z = 0 and the
  sheave trains at x = +-gauge/2.
- Carriers: pivot at the cable clamp, hanging along -Z. Runtime pieces: CarrierHead (clamp and spring box),
  CarrierRod (rod or cord, 1 m long, scaled), CarrierEnd (disc or bar, pivot at its top). CarrierEmpty and
  CarrierRidden are the assembled poses.
"""
import math

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

ROOF = "ROOF"
ROOF_MATERIAL = "MogulRoofSlate"  # Unity remaps it to the SnowLit roof material (ModelImport.RoofMaterials)

WHEEL_HEIGHT = 4.5          # cable groove above the ground (m)
HEAD_DROP = 1.0             # Head reaches 1 m below the cable point; the mast ends there
SPRING_BOX_BOTTOM = 0.75    # carrier head reaches this far below the cable
CABLE_CLEARANCE_REF = 6.0   # ridden pose reference: 6 m cable
RIDER_HEIGHT = 0.75         # ridden disc or bar above the ground (spec 0.6-0.9 m)
EMPTY_DROP = 1.5            # empty disc or bar below the cable (design ~1.5 m)

TYPES = {
    # name: (gauge, frame colour, bar)
    "Button": {"gauge": 2.5, "colour": "lift-yellow"},
    "TBar": {"gauge": 3.2, "colour": "lift-orange"},
}


# --- primitives -------------------------------------------------------------------------------------------------


def _fix(bm, faces):
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def hexa(bm, tags, corners, swatch, top=None):
    """Six-sided solid from 8 corners: bottom 4 then top 4, same winding."""
    v = [bm.verts.new(c) for c in corners]
    quads = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    faces = [bm.faces.new([v[i] for i in q]) for q in quads]
    _fix(bm, faces)
    for k, f in enumerate(faces):
        tags[f] = top if (top is not None and k == 1) else swatch
    return faces


def box(bm, tags, lo, hi, swatch, top=None):
    x0, x1 = sorted((lo[0], hi[0]))
    y0, y1 = sorted((lo[1], hi[1]))
    z0, z1 = sorted((lo[2], hi[2]))
    return hexa(bm, tags, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                           (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], swatch, top)


def beam(bm, tags, p0, p1, w, swatch, d=None):
    """A square-section bar from p0 to p1 (w across, d deep)."""
    p0, p1 = Vector(p0), Vector(p1)
    u = (p1 - p0).normalized()
    ref = Vector((0, 0, 1)) if abs(u.z) < 0.9 else Vector((1, 0, 0))
    s = u.cross(ref).normalized() * (w / 2)
    t = s.cross(u).normalized() * ((d or w) / 2)
    ring = [-s - t, s - t, s + t, -s + t]
    return hexa(bm, tags, [p0 + r for r in ring] + [p1 + r for r in ring], swatch)


def _ring_point(axis, c, r, a, h):
    ca, sa = math.cos(a) * r, math.sin(a) * r
    if axis == "z":
        return (c[0] + ca, c[1] + sa, h)
    if axis == "x":
        return (h, c[1] + ca, c[2] + sa)
    return (c[0] + ca, h, c[2] + sa)


def cylinder(bm, tags, centre, axis, r, h0, h1, seg, swatch, caps=True, phase=0.0):
    """Cylinder along `axis` ('x', 'y' or 'z') through `centre`, from h0 to h1 along that axis."""
    angles = [phase + 2 * math.pi * i / seg for i in range(seg)]
    lo = [bm.verts.new(_ring_point(axis, centre, r, a, h0)) for a in angles]
    hi = [bm.verts.new(_ring_point(axis, centre, r, a, h1)) for a in angles]
    faces = [bm.faces.new((lo[i], lo[(i + 1) % seg], hi[(i + 1) % seg], hi[i])) for i in range(seg)]
    if caps:
        faces.append(bm.faces.new(list(reversed(lo))))
        faces.append(bm.faces.new(hi))
    _fix(bm, faces)
    for f in faces:
        tags[f] = swatch
    return faces


def disc(bm, tags, centre, r, z, seg, swatch):
    """A flat horizontal polygon facing up and one facing down (two-sided, no rim)."""
    vs = [bm.verts.new((centre[0] + r * math.cos(2 * math.pi * i / seg), centre[1] + r * math.sin(2 * math.pi * i / seg), z))
          for i in range(seg)]
    top = bm.faces.new(vs)
    vs2 = [bm.verts.new(v.co.copy()) for v in reversed(vs)]
    bottom = bm.faces.new(vs2)
    top.normal_update()
    if top.normal.z < 0:
        top.normal_flip()
    bottom.normal_update()
    if bottom.normal.z > 0:
        bottom.normal_flip()
    tags[top] = tags[bottom] = swatch
    return [top, bottom]


def ring(bm, tags, centre, r_in, r_out, z0, z1, seg, swatch):
    """Horizontal annulus with thickness (a bullwheel rim)."""
    def pts(r, z):
        return [bm.verts.new((centre[0] + r * math.cos(2 * math.pi * i / seg), centre[1] + r * math.sin(2 * math.pi * i / seg), z))
                for i in range(seg)]
    oi, oo, ti, to = pts(r_in, z0), pts(r_out, z0), pts(r_in, z1), pts(r_out, z1)
    faces = []
    for i in range(seg):
        j = (i + 1) % seg
        faces.append(bm.faces.new((to[i], to[j], ti[j], ti[i])))   # top
        faces.append(bm.faces.new((oi[i], oi[j], oo[j], oo[i])))   # bottom
        faces.append(bm.faces.new((oo[i], oo[j], to[j], to[i])))   # outer
        faces.append(bm.faces.new((ti[i], ti[j], oi[j], oi[i])))   # inner
    for f in faces:
        f.normal_update()
    # outward-facing normals: recalc works on closed shells
    _fix(bm, faces)
    for f in faces:
        tags[f] = swatch
    return faces


def hut(bm, tags, x0, x1, y0, y1, wall_h, pitch=30.0, over=0.3, lod=0, door_side="+x", window_side="+y"):
    """Timber operator hut with a gable roof along X (ridge parallel to X), roof on the snow-collecting slot."""
    box(bm, tags, (x0, y0, 0.25), (x1, y1, wall_h), "timber")
    cy = (y0 + y1) / 2
    half = (y1 - y0) / 2 + over
    rise = math.tan(math.radians(pitch)) * ((y1 - y0) / 2)
    ridge = wall_h + rise
    t = 0.16
    xa, xb = x0 - over, x1 + over
    eave_drop = math.tan(math.radians(pitch)) * over
    # Two roof slabs (bottom then top corners), each from the eave to the ridge.
    for sign in (-1, 1):
        ye = cy + sign * half
        ze = wall_h - eave_drop
        hexa(bm, tags, [(xa, ye, ze), (xb, ye, ze), (xb, cy, ridge), (xa, cy, ridge),
                        (xa, ye, ze + t), (xb, ye, ze + t), (xb, cy, ridge + t), (xa, cy, ridge + t)], ROOF)
    # Gable triangles.
    for x in (x0, x1):
        vs = [bm.verts.new(p) for p in ((x, y0, wall_h), (x, y1, wall_h), (x, cy, ridge))]
        f = bm.faces.new(vs)
        f.normal_update()
        if (f.normal.x > 0) != (x == x1):
            f.normal_flip()
        tags[f] = "timber-dark"
    if lod > 0:
        return
    # Window towards the loading area and a door.
    wx = (x0 + x1) / 2
    if window_side == "+y":
        box(bm, tags, (wx - 0.6, y1, 1.1), (wx + 0.6, y1 + 0.06, 1.9), "glass")
        box(bm, tags, (wx - 0.7, y1, 1.0), (wx + 0.7, y1 + 0.1, 1.08), "timber-dark")
    else:
        box(bm, tags, (wx - 0.6, y0 - 0.06, 1.1), (wx + 0.6, y0, 1.9), "glass")
        box(bm, tags, (wx - 0.7, y0 - 0.1, 1.0), (wx + 0.7, y0, 1.08), "timber-dark")
    dx = x1 if door_side == "+x" else x0
    out = 0.06 if door_side == "+x" else -0.06
    box(bm, tags, (dx, cy - 0.45, 0.25), (dx + out, cy + 0.45, 2.1), "timber-dark")


# --- stations ---------------------------------------------------------------------------------------------------


def bullwheel(gauge, colour, lod=0):
    """The turning bullwheel on its own (exported as the Bullwheel part so the lift view can spin it): rim with
    the cable groove at radius gauge/2, hub and spokes. Pivot on the ground under the axis, like the stations."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    seg = 24 if lod == 0 else 8
    ring(bm, tags, (0, 0), r - 0.14, r + 0.06, WHEEL_HEIGHT - 0.13, WHEEL_HEIGHT + 0.13, seg, "galvanised")
    if lod > 0:
        # Far away: two bars across the wheel stand in for the hub and spokes.
        for a in (0.0, math.pi / 2):
            beam(bm, tags, ((r - 0.12) * math.cos(a), (r - 0.12) * math.sin(a), WHEEL_HEIGHT),
                 (-(r - 0.12) * math.cos(a), -(r - 0.12) * math.sin(a), WHEEL_HEIGHT), 0.14, colour, 0.18)
    else:
        cylinder(bm, tags, (0, 0, 0), "z", 0.32, WHEEL_HEIGHT - 0.2, WHEEL_HEIGHT + 0.25, 12, "steel")
    for i in range(6 if lod == 0 else 0):
        a = math.pi * i / 6
        p0 = (0.3 * math.cos(a), 0.3 * math.sin(a), WHEEL_HEIGHT)
        p1 = ((r - 0.12) * math.cos(a), (r - 0.12) * math.sin(a), WHEEL_HEIGHT)
        beam(bm, tags, p0, p1, 0.12, colour, 0.16)
        if lod == 0:
            p0 = (-0.3 * math.cos(a), -0.3 * math.sin(a), WHEEL_HEIGHT)
            p1 = (-(r - 0.12) * math.cos(a), -(r - 0.12) * math.sin(a), WHEEL_HEIGHT)
            beam(bm, tags, p0, p1, 0.12, colour, 0.16)
    return bm, tags


def drive(bm, tags, gauge, colour, behind, lod=0):
    """Shaft, gearbox, electric motor and the A-frame holding the bullwheel (a separate part). `behind` is -1
    (base: frame on the downhill side) or +1 (top: frame on the uphill side)."""
    b = behind
    # Shaft and right-angle gearbox above the hub.
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.13, WHEEL_HEIGHT + 0.25, 5.15, 8, "steel")
    box(bm, tags, (-0.5, -0.5, 5.15), (0.5, 0.5, 5.85), "slate")
    # Electric motor: a large ribbed cylinder lying along the line, behind the gearbox.
    m0, m1 = b * 0.5, b * 2.05
    mz = 5.5
    cylinder(bm, tags, (0, 0, mz), "y", 0.46, m0, m1, 16 if lod == 0 else 6, "motor-green")
    if lod == 0:
        for k in range(5):
            y = m0 + (m1 - m0) * (0.15 + 0.17 * k)
            cylinder(bm, tags, (0, 0, mz), "y", 0.52, y - b * 0.04, y + b * 0.04, 16, "motor-green", caps=False)
        cylinder(bm, tags, (0, 0, mz), "y", 0.32, m1, m1 + b * 0.25, 12, "slate")         # fan cowl
        box(bm, tags, (0.42, m0 + b * 0.4, mz - 0.15), (0.62, m0 + b * 0.8, mz + 0.2), "slate")  # terminal box
        box(bm, tags, (-0.5, m0, mz - 0.62), (0.5, m1, mz - 0.46), "steel")               # motor bed
    # A-frame portal behind the drive, with a boom over the gearbox.
    fy = b * 2.75
    top_z = 6.55
    for sx in (-1, 1):
        beam(bm, tags, (sx * 1.4, fy, 0.25), (sx * 0.28, fy, top_z), 0.3, colour)
    if lod == 0:
        beam(bm, tags, (-1.05, fy, 2.4), (1.05, fy, 2.4), 0.2, colour)
    beam(bm, tags, (0, fy, top_z - 0.2), (0, -b * 0.15, top_z - 0.2), 0.38, colour)
    beam(bm, tags, (0, 0, top_z - 0.4), (0, 0, 5.85), 0.26, colour)                    # hanger to the gearbox
    if lod == 0:
        beam(bm, tags, (0, fy, 3.6), (0, b * 1.0, top_z - 0.35), 0.2, colour)          # strut
        beam(bm, tags, (-0.75, fy, 4.6), (0.75, fy, 4.6), 0.14, colour)
        # Service platform with a rail beside the motor.
        box(bm, tags, (-1.25, m0, 4.92), (-0.55, m1, 5.0), "galvanised")
        for y in (m0, m1):
            beam(bm, tags, (-1.22, y, 5.0), (-1.22, y, 6.0), 0.06, colour)
        beam(bm, tags, (-1.22, m0, 6.0), (-1.22, m1, 6.0), 0.06, colour)


def pad(bm, tags, x0, x1, y0, y1):
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 0.25), "concrete")


def base_station(gauge, colour, lod=0):
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    pad(bm, tags, -3.6, 4.6, -5.8, 3.8)
    drive(bm, tags, gauge, colour, -1, lod)
    hut(bm, tags, 1.9, 4.5, -5.6, -3.2, 2.5, lod=lod, door_side="+x", window_side="+y")
    # Loading area at the bottom of the up side: a deck under the up cable with a rubber loading line, a fence
    # line on the outside and a sign post.
    box(bm, tags, (r - 0.9, 0.5, 0.25), (r + 1.6, 3.8, 0.38), "timber")
    if lod == 0:
        box(bm, tags, (r - 0.7, 1.2, 0.38), (r + 1.4, 1.35, 0.4), "rubber")
        n = 6
        for i in range(n):
            y = 0.6 + (3.6 - 0.6) * i / (n - 1)
            beam(bm, tags, (r + 1.9, y, 0.25), (r + 1.9, y, 1.3), 0.1, "timber-dark")
        for z in (0.75, 1.2):
            beam(bm, tags, (r + 1.9, 0.6, z), (r + 1.9, 3.6, z), 0.07, colour)
        beam(bm, tags, (r + 2.5, 0.3, 0.25), (r + 2.5, 0.3, 2.6), 0.1, "steel")
        box(bm, tags, (r + 2.05, 0.25, 2.0), (r + 2.95, 0.35, 2.6), colour)
    else:
        box(bm, tags, (r + 1.85, 0.6, 0.25), (r + 1.95, 3.6, 1.25), colour)
    return bm, tags


def top_station(gauge, colour, lod=0):
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    pad(bm, tags, -3.8, 3.8, -3.9, 4.8)
    drive(bm, tags, gauge, colour, 1, lod)
    hut(bm, tags, -3.6, -1.9, 2.1, 3.9, 2.2, lod=lod, door_side="-x", window_side="-y")
    # Unloading ramp under the up side before the wheel, sloping down to the outside; a stop post beside it.
    x0, x1 = r - 0.6, r + 2.0
    y0, y1 = -3.8, -0.7
    hexa(bm, tags, [(x0, y0, 0.25), (x1, y0, 0.25), (x1, y1, 0.25), (x0, y1, 0.25),
                    (x0, y0, 0.7), (x1, y0, 0.3), (x1, y1, 0.3), (x0, y1, 0.7)], "snow-shade", top="snow")
    if lod == 0:
        beam(bm, tags, (r + 2.3, -0.6, 0.25), (r + 2.3, -0.6, 2.4), 0.12, "steel")
        beam(bm, tags, (r + 2.3, -0.6, 2.3), (r + 0.4, -0.6, 2.3), 0.08, colour)
        box(bm, tags, (r + 2.2, -0.7, 1.4), (r + 2.4, -0.5, 1.8), "window")
    return bm, tags


# --- pole pieces ------------------------------------------------------------------------------------------------


def pole_foundation(lod=0):
    bm, tags = bmesh.new(), {}
    if lod == 0:
        hexa(bm, tags, [(-0.6, -0.6, -0.2), (0.6, -0.6, -0.2), (0.6, 0.6, -0.2), (-0.6, 0.6, -0.2),
                        (-0.45, -0.45, 0.45), (0.45, -0.45, 0.45), (0.45, 0.45, 0.45), (-0.45, 0.45, 0.45)], "concrete")
        box(bm, tags, (-0.32, -0.32, 0.45), (0.32, 0.32, 0.5), "galvanised")
        for sx in (-1, 1):
            for sy in (-1, 1):
                box(bm, tags, (sx * 0.24 - 0.03, sy * 0.24 - 0.03, 0.5), (sx * 0.24 + 0.03, sy * 0.24 + 0.03, 0.58), "steel")
    else:
        vs = [bm.verts.new(p) for p in ((-0.55, -0.55, 0.0), (0.55, -0.55, 0.0), (0.55, 0.55, 0.0), (-0.55, 0.55, 0.0), (0, 0, 0.5))]
        faces = [bm.faces.new((vs[i], vs[(i + 1) % 4], vs[4])) for i in range(4)]
        _fix(bm, faces)
        for f in faces:
            tags[f] = "concrete"
    return bm, tags


def pole_mast(colour, lod=0):
    """A plain 1 m unit tube from the ground up, scaled in height at assembly (no details that would stretch)."""
    bm, tags = bmesh.new(), {}
    if lod == 0:
        cylinder(bm, tags, (0, 0, 0), "z", 0.17, 0.0, 1.0, 12, colour)
    else:
        cylinder(bm, tags, (0, 0, 0), "z", 0.17, 0.0, 1.0, 4, colour, caps=False, phase=math.pi / 4)
    return bm, tags


def pole_head(gauge, colour, lod=0):
    """Crossarm with a sheave train under each cable (sheave tops at z = 0), a catwalk and a lamp."""
    bm, tags = bmesh.new(), {}
    r = gauge / 2
    box(bm, tags, (-(r + 0.45), -0.13, -0.78), (r + 0.45, 0.13, -0.5), colour)
    box(bm, tags, (-0.2, -0.2, -HEAD_DROP), (0.2, 0.2, -0.5), colour)
    for sx in (-1, 1):
        x = sx * r
        if lod == 0:
            for side in (-1, 1):
                box(bm, tags, (x + side * 0.07 - 0.015, -0.78, -0.5), (x + side * 0.07 + 0.015, 0.78, -0.12), "galvanised")
            for y in (-0.57, -0.19, 0.19, 0.57):
                cylinder(bm, tags, (0, y, -0.14), "x", 0.14, x - 0.05, x + 0.05, 6, "rubber", phase=math.pi / 2)
        else:
            box(bm, tags, (x - 0.08, -0.75, -0.5), (x + 0.08, 0.75, 0.0), "rubber")
    if lod == 0:
        box(bm, tags, (-(r + 0.3), 0.15, -0.84), (r + 0.3, 0.6, -0.78), "galvanised")
        for x in (-(r + 0.3), r + 0.3):
            beam(bm, tags, (x, 0.58, -0.78), (x, 0.58, -0.15), 0.05, colour)
        beam(bm, tags, (-(r + 0.3), 0.58, -0.18), (r + 0.3, 0.58, -0.18), 0.05, colour)
        box(bm, tags, (-0.1, -0.1, -0.5), (0.1, 0.1, -0.32), "window")
    return bm, tags


# --- carriers ---------------------------------------------------------------------------------------------------


def carrier_head(kind, colour, lod=0):
    """Cable clamp and spring box, from the clamp (z = 0) down to SPRING_BOX_BOTTOM."""
    bm, tags = bmesh.new(), {}
    if lod > 0:
        box(bm, tags, (-0.1, -0.12, -SPRING_BOX_BOTTOM), (0.1, 0.12, 0.05), colour)
        return bm, tags
    box(bm, tags, (-0.06, -0.16, -0.1), (0.06, 0.16, 0.05), "steel")
    beam(bm, tags, (0, 0, -0.1), (0, 0, -0.22), 0.05, "steel")
    if kind == "Button":
        cylinder(bm, tags, (0, 0, 0), "z", 0.11, -SPRING_BOX_BOTTOM, -0.22, 8, colour)
    else:
        box(bm, tags, (-0.13, -0.11, -SPRING_BOX_BOTTOM), (0.13, 0.11, -0.22), colour)   # spring box with the cord reel
    return bm, tags


def carrier_rod(kind, lod=0):
    """The telescopic rod (Button) or cord (T-bar), 1 m long from z = 0 down to -1, scaled at runtime."""
    bm, tags = bmesh.new(), {}
    if kind == "Button":
        cylinder(bm, tags, (0, 0, 0), "z", 0.024, -1.0, 0.0, 8 if lod == 0 else 3, "galvanised", caps=False)
    else:
        cylinder(bm, tags, (0, 0, 0), "z", 0.012, -1.0, 0.0, 4 if lod == 0 else 3, "rubber", caps=False)
    return bm, tags


def carrier_end(kind, colour, lod=0):
    """Button: a 0.3 m disc. T-bar: an anchor bar 1.0 m wide with a seat pad each side. Pivot at the top."""
    bm, tags = bmesh.new(), {}
    if kind == "Button":
        if lod == 0:
            box(bm, tags, (-0.035, -0.035, -0.06), (0.035, 0.035, 0.0), "steel")
            cylinder(bm, tags, (0, 0, 0), "z", 0.15, -0.11, -0.06, 10, colour)
        else:
            disc(bm, tags, (0, 0), 0.15, -0.085, 6, colour)
        return bm, tags
    if lod == 0:
        box(bm, tags, (-0.03, -0.03, -0.45), (0.03, 0.03, 0.0), colour)
        box(bm, tags, (-0.5, -0.04, -0.53), (0.5, 0.04, -0.45), colour)
        for sx in (-1, 1):
            box(bm, tags, (sx * 0.1, -0.09, -0.6), (sx * 0.42, 0.06, -0.53), "rubber")
            box(bm, tags, (sx * 0.5 - 0.03, -0.04, -0.62), (sx * 0.5 + 0.03, 0.04, -0.45), colour)
    else:
        box(bm, tags, (-0.5, -0.04, -0.55), (0.5, 0.04, -0.45), colour)
    return bm, tags


def end_drop(kind):
    """How far below its pivot the disc or bar's riding point is (the disc centre / the bar)."""
    return 0.085 if kind == "Button" else 0.5


def carrier_pose(kind, colour, ridden, lod=0):
    """Head + rod/cord + end, assembled for the empty or ridden pose (rod scaled along Z)."""
    head_bm, head_tags = carrier_head(kind, colour, lod)
    rod_bm, rod_tags = carrier_rod(kind, lod)
    end_bm, end_tags = carrier_end(kind, colour, lod)
    target = -(CABLE_CLEARANCE_REF - RIDER_HEIGHT) if ridden else -EMPTY_DROP
    end_top = target + end_drop(kind)
    rod_len = -SPRING_BOX_BOTTOM - end_top
    bmesh.ops.scale(rod_bm, vec=(1, 1, rod_len), verts=rod_bm.verts)
    bmesh.ops.translate(rod_bm, vec=(0, 0, -SPRING_BOX_BOTTOM), verts=rod_bm.verts)
    bmesh.ops.translate(end_bm, vec=(0, 0, end_top), verts=end_bm.verts)
    return merge([(head_bm, head_tags), (rod_bm, rod_tags), (end_bm, end_tags)])


def merge(parts):
    """Joins several (bmesh, tags) into one, keeping each face's tag."""
    bm, tags = bmesh.new(), {}
    for src, src_tags in parts:
        vmap = {v: bm.verts.new(v.co) for v in src.verts}
        for f in src.faces:
            nf = bm.faces.new([vmap[v] for v in f.verts])
            tags[nf] = src_tags.get(f, "steel")
        src.free()
    return bm, tags


# --- objects ----------------------------------------------------------------------------------------------------


def roof_material():
    mat = bpy.data.materials.get(ROOF_MATERIAL) or bpy.data.materials.new(ROOF_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    srgb = [int(mb.COLOURS["slate"][i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    bsdf.inputs["Base Color"].default_value = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb] + [1.0]
    return mat


def finish(name, bm, tags, parent, collection):
    """bmesh -> object with palette UVs per face; ROOF faces go to slot 1 (MogulRoofSlate)."""
    swatches = [tags.get(f, "steel") for f in bm.faces]
    me = bpy.data.meshes.get(name)
    if me is not None:
        bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    old = bpy.data.objects.get(name)
    if old is not None:
        bpy.data.objects.remove(old, do_unlink=True)
    obj = bpy.data.objects.new(name, me)
    collection.objects.link(obj)
    obj.parent = parent
    me.materials.append(mb.palette_material())
    for swatch in set(swatches) - {ROOF}:
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    if ROOF in swatches:
        me.materials.append(roof_material())
        for poly, s in zip(me.polygons, swatches):
            if s == ROOF:
                poly.material_index = 1
    return obj
