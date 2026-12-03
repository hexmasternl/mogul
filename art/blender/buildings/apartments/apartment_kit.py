"""Apartment kit (assets-apartment-assets design §6): the modular parts every apartment design is assembled from.

Run inside Blender with art/blender on sys.path. Every part function adds faces to a shared bmesh and records
each face's look in `tags` (a palette swatch name, ROOF for the snow-collecting roof slot, or "snow").

Frame (Blender): 1 unit = 1 m, X = width, Y = depth with the FRONT at -Y (exports to Unity +Z), Z up.
The pivot is the footprint centre at the bottom of the lowest level. Each level is 3.0 m tall.

Kit parts
- wall bays (timber or plaster), plinth band, corner posts, floor bands      -> level_shell()
- windows with frame, glass, shutters and a snow-collecting sill             -> window()
- doors with a small canopy                                                   -> door()
- balcony module (floor, balusters, rail) along any wall                      -> balcony()
- pitched-roof generator, 25 deg, 1.0 m overhang                              -> gable_roof(), gable_wall()
- garage bay (stone level, 3 m doors, ledge)                                  -> garage_level()
- perimeter beam where the poles meet the building                           -> perimeter_beam()
- chimney                                                                     -> chimney()
- exterior side stair (Luxurious entrance)                                    -> side_stair()
- Heavy-cap parts: roof cap with a rounded cornice, rail and ledge rolls      -> roof_snow_cap(), snow_roll()
"""
import math

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

ROOF = "ROOF"
SNOW = "snow"
ROOF_MATERIAL = "MogulApartmentRoof"
ROOF_HEX = "3d4a57"  # slate; Unity remaps the slot to ApartmentRoof_{level}.mat

LEVEL_H = 3.0
PITCH = 25.0
OVERHANG = 1.0
ROOF_T = 0.22
CAP_T = 0.42          # Heavy cap thickness (design: 0.3-0.5 m)
CAP_OVER = 0.25       # Heavy cap reaches this far past the roof edge
PLINTH_H = 0.9
BEAM_H = 0.3


# --- low-level solids -----------------------------------------------------------------------------------------


def _fix_normals(bm, faces):
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def hexa(bm, tags, corners, swatch, top=None):
    """Six-sided solid from 8 corners: bottom 4 then top 4, same winding."""
    v = [bm.verts.new(c) for c in corners]
    quads = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    faces = [bm.faces.new([v[i] for i in q]) for q in quads]
    _fix_normals(bm, faces)
    for k, f in enumerate(faces):
        tags[f] = top if (top is not None and k == 1) else swatch
    return faces


def box(bm, tags, lo, hi, swatch, top=None):
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    x0, x1 = min(x0, x1), max(x0, x1)
    y0, y1 = min(y0, y1), max(y0, y1)
    z0, z1 = min(z0, z1), max(z0, z1)
    return hexa(bm, tags, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                           (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], swatch, top)


def loft(bm, tags, stations, along, swatch, cx=0.0, cy=0.0):
    """Closed profiles [(a, [(s, z), ...]), ...] lofted along X or Y; the ends are capped."""
    rings = []
    for a, profile in stations:
        ring = []
        for s, z in profile:
            p = (cx + a, cy + s, z) if along == "x" else (cx + s, cy + a, z)
            ring.append(bm.verts.new(p))
        rings.append(ring)
    faces = []
    n = len(rings[0])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            faces.append(bm.faces.new((r0[i], r0[j], r1[j], r1[i])))
    faces.append(bm.faces.new(list(reversed(rings[0]))))
    faces.append(bm.faces.new(rings[-1]))
    _fix_normals(bm, faces)
    for f in faces:
        tags[f] = swatch
    return faces


# --- wall-relative helpers --------------------------------------------------------------------------------------

# A wall is described by its outward direction: "front" (-Y), "back" (+Y), "left" (-X), "right" (+X).
OUT = {"front": Vector((0, -1, 0)), "back": Vector((0, 1, 0)), "left": Vector((-1, 0, 0)), "right": Vector((1, 0, 0))}


def wall_slab(bm, tags, side, wall_pos, along_c, half_w, z0, z1, d0, d1, swatch, top=None):
    """A box on the outside of a wall: `wall_pos` is the wall plane coordinate (y for front/back, x for sides),
    `along_c` the centre along the wall, d0..d1 the distance out from the wall plane."""
    out = OUT[side]
    if side in ("front", "back"):
        y0 = wall_pos + out.y * d0
        y1 = wall_pos + out.y * d1
        return box(bm, tags, (along_c - half_w, y0, z0), (along_c + half_w, y1, z1), swatch, top)
    x0 = wall_pos + out.x * d0
    x1 = wall_pos + out.x * d1
    return box(bm, tags, (x0, along_c - half_w, z0), (x1, along_c + half_w, z1), swatch, top)


def window(bm, tags, side, wall_pos, along_c, z_c, w=1.1, h=1.3, shutters=True, detail=True):
    """Frame, glass and a sill whose top is the snow-collecting roof slot. Shutters on detailed windows."""
    if not detail:
        wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.0, 0.03, "glass")
        return
    wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.08, z_c - h / 2 - 0.08, z_c + h / 2 + 0.08, 0.0, 0.05, "timber-dark")
    wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.05, 0.07, "glass")
    wall_slab(bm, tags, side, wall_pos, along_c, 0.03, z_c - h / 2, z_c + h / 2, 0.07, 0.09, "timber-dark")  # mullion
    wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.14, z_c - h / 2 - 0.16, z_c - h / 2 - 0.08, 0.0, 0.2,
              "timber-dark", top=ROOF)  # sill
    if shutters:
        for s in (-1, 1):
            wall_slab(bm, tags, side, wall_pos, along_c + s * (w / 2 + 0.08 + w / 4), w / 4, z_c - h / 2, z_c + h / 2,
                      0.02, 0.06, "timber-light" if s < 0 else "timber-light")


def sill_points(side, wall_pos, along_c, z_c, w=1.1, h=1.3):
    """Where a window's sill is, for the Heavy cap rolls: (start, end, z_top, out-offset)."""
    return (side, wall_pos, along_c - w / 2 - 0.1, along_c + w / 2 + 0.1, z_c - h / 2 - 0.08)


def door(bm, tags, side, wall_pos, along_c, z0, w=1.1, h=2.2, canopy=True, detail=True):
    wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.1, z0, z0 + h + 0.1, 0.0, 0.05, "timber-dark")
    wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z0, z0 + h, 0.05, 0.08, "timber")
    if detail:
        for k in range(1, 4):
            wall_slab(bm, tags, side, wall_pos, along_c, w / 2 - 0.08, z0 + k * h / 4 - 0.03, z0 + k * h / 4, 0.08, 0.1,
                      "timber-dark")
        if canopy:
            wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.45, z0 + h + 0.25, z0 + h + 0.4, 0.0, 1.0,
                      "timber-dark", top=ROOF)
            for s in (-1, 1):
                wall_slab(bm, tags, side, wall_pos, along_c + s * (w / 2 + 0.35), 0.04, z0 + h - 0.3, z0 + h + 0.25,
                          0.05, 0.9, "timber-dark")


def level_shell(bm, tags, W, D, z0, swatch, plinth=False, posts=True, front_inset=0.0, detail=True):
    """One storey's walls as a box (front wall pulled back by `front_inset` for a loggia), with a plaster
    plinth band, timber corner posts and a floor band on top."""
    y0 = -D / 2 + front_inset
    box(bm, tags, (-W / 2, y0, z0), (W / 2, D / 2, z0 + LEVEL_H), swatch)
    if plinth:
        box(bm, tags, (-W / 2 - 0.04, y0 - 0.04, z0), (W / 2 + 0.04, D / 2 + 0.04, z0 + PLINTH_H), "plaster",
            top="timber-dark")
    if detail and posts:
        for sx in (-1, 1):
            for sy, yy in ((-1, y0), (1, D / 2)):
                box(bm, tags, (sx * W / 2 - 0.12, yy - 0.12, z0), (sx * W / 2 + 0.12, yy + 0.12, z0 + LEVEL_H), "timber-dark")
    if detail:
        box(bm, tags, (-W / 2 - 0.06, y0 - 0.06, z0 + LEVEL_H - 0.18), (W / 2 + 0.06, D / 2 + 0.06, z0 + LEVEL_H),
            "timber-dark")


def perimeter_beam(bm, tags, W, D, z0=0.0):
    """The beam frame at the base that the poles meet (design §3)."""
    box(bm, tags, (-W / 2 - 0.05, -D / 2 - 0.05, z0), (W / 2 + 0.05, D / 2 + 0.05, z0 + BEAM_H), "timber-dark")


def garage_level(bm, tags, W, D, doors, detail=True):
    """3 m stone garage level with `doors` 3 m garage doors on the front and a snow-collecting ledge on top."""
    box(bm, tags, (-W / 2, -D / 2, 0), (W / 2, D / 2, LEVEL_H), "stone")
    box(bm, tags, (-W / 2 - 0.15, -D / 2 - 0.15, LEVEL_H - 0.2), (W / 2 + 0.15, D / 2 + 0.15, LEVEL_H),
        "rock-dark", top=ROOF)
    xs = [0.0] if doors == 1 else [-W / 4 - 0.2, W / 4 + 0.2]
    for x in xs:
        wall_slab(bm, tags, "front", -D / 2, x, 1.6, 0.0, 2.6, 0.0, 0.05, "rock-dark")
        wall_slab(bm, tags, "front", -D / 2, x, 1.5, 0.0, 2.45, 0.05, 0.08, "timber")
        if detail:
            for k in range(1, 5):
                wall_slab(bm, tags, "front", -D / 2, x, 1.45, k * 0.49 - 0.025, k * 0.49 + 0.0, 0.08, 0.1, "timber-dark")
    if detail:
        # Corner quoins and two small windows on each side.
        for sx in (-1, 1):
            for sy in (-1, 1):
                for k in range(5):
                    z = 0.15 + k * 0.58
                    long_x = 0.6 if k % 2 == 0 else 0.35
                    long_y = 0.35 if k % 2 == 0 else 0.6
                    x_in, y_in = sx * (W / 2 - long_x), sy * (D / 2 - long_y)
                    box(bm, tags, (x_in, sy * D / 2, z), (sx * W / 2 + sx * 0.05, sy * D / 2 + sy * 0.05, z + 0.4), "rock")
                    box(bm, tags, (sx * W / 2, y_in, z), (sx * W / 2 + sx * 0.05, sy * D / 2, z + 0.4), "rock")
        for side, pos in (("left", -W / 2), ("right", W / 2)):
            window(bm, tags, side, pos, -D / 6, 1.9, 0.7, 0.5, shutters=False)
            window(bm, tags, side, pos, D / 6, 1.9, 0.7, 0.5, shutters=False)


def balcony(bm, tags, side, wall_pos, along_c, half_len, z_floor, depth=1.2, detail=True, brackets=True):
    """Floor (top is the roof slot so it collects snow), balusters and a rail, cantilevered from a wall.
    Returns the rail-top segment for the Heavy cap: (side, wall_pos, a0, a1, z_top, out)."""
    wall_slab(bm, tags, side, wall_pos, along_c, half_len, z_floor - 0.18, z_floor, 0.0, depth, "timber-dark", top=ROOF)
    rail_z = z_floor + 1.0
    if detail:
        n = max(2, int(half_len * 2 / 0.25))
        for k in range(n + 1):
            a = along_c - half_len + 0.05 + k * (2 * half_len - 0.1) / n
            wall_slab(bm, tags, side, wall_pos, a, 0.035, z_floor, rail_z - 0.08, depth - 0.1, depth - 0.04, "timber")
        for s in (-1, 1):
            # side rails back to the wall
            a = along_c + s * (half_len - 0.05)
            wall_slab(bm, tags, side, wall_pos, a, 0.05, rail_z - 0.08, rail_z, 0.0, depth, "timber-dark")
            wall_slab(bm, tags, side, wall_pos, a, 0.03, z_floor, rail_z - 0.08, 0.1, depth - 0.1, "timber")
        # brackets under the floor
        for a in ((along_c - half_len + 0.3, along_c, along_c + half_len - 0.3) if brackets else ()):
            wall_slab(bm, tags, side, wall_pos, a, 0.06, z_floor - 0.6, z_floor - 0.18, 0.0, 0.25, "timber-dark")
    else:
        wall_slab(bm, tags, side, wall_pos, along_c, half_len, z_floor, rail_z - 0.08, depth - 0.1, depth - 0.04, "timber")
    wall_slab(bm, tags, side, wall_pos, along_c, half_len, rail_z - 0.08, rail_z, depth - 0.12, depth, "timber-dark")
    return (side, wall_pos, along_c - half_len, along_c + half_len, rail_z, depth - 0.06)


def gable_roof(bm, tags, cx, cy, length, span, eave_z, along, pitch=PITCH, over_side=OVERHANG, over_gable=OVERHANG,
               thick=ROOF_T, ridge_cap=True, back_only=False, front_extra=0.0):
    """Two roof slabs meeting at a ridge along X or Y. All faces use the roof slot (undersides never get snow).
    Returns the ridge height (bottom of the slabs at the ridge)."""
    t = math.tan(math.radians(pitch))
    half = span / 2 + over_side
    ridge_z = eave_z + (span / 2) * t
    low = ridge_z - half * t
    a0, a1 = -length / 2 - over_gable - front_extra, length / 2 + over_gable

    def p(a, s, z):
        return (cx + a, cy + s, z) if along == "x" else (cx + s, cy + a, z)

    for s in (-1, 1):
        se = s * half
        hexa(bm, tags, [p(a0, 0, ridge_z), p(a1, 0, ridge_z), p(a1, se, low), p(a0, se, low),
                        p(a0, 0, ridge_z + thick), p(a1, 0, ridge_z + thick), p(a1, se, low + thick),
                        p(a0, se, low + thick)], ROOF)
    if ridge_cap:
        hexa(bm, tags, [p(a0, -0.14, ridge_z + thick - 0.03), p(a1, -0.14, ridge_z + thick - 0.03),
                        p(a1, 0.14, ridge_z + thick - 0.03), p(a0, 0.14, ridge_z + thick - 0.03),
                        p(a0, -0.14, ridge_z + thick + 0.07), p(a1, -0.14, ridge_z + thick + 0.07),
                        p(a1, 0.14, ridge_z + thick + 0.07), p(a0, 0.14, ridge_z + thick + 0.07)], ROOF)
    return ridge_z


def gable_wall(bm, tags, cx, cy, a, span, eave_z, ridge_z, along, swatch="timber", depth=0.2):
    """Triangular wall under the roof at a gable end, at distance `a` along the ridge axis."""
    pts = []
    for da in (-depth / 2, depth / 2):
        for s, z in ((-span / 2, eave_z), (span / 2, eave_z), (0, ridge_z)):
            pts.append((cx + a + da, cy + s, z) if along == "x" else (cx + s, cy + a + da, z))
    v = [bm.verts.new(q) for q in pts]
    faces = [bm.faces.new((v[0], v[1], v[2])), bm.faces.new((v[3], v[4], v[5])),
             bm.faces.new((v[0], v[1], v[4], v[3])), bm.faces.new((v[1], v[2], v[5], v[4])),
             bm.faces.new((v[2], v[0], v[3], v[5]))]
    _fix_normals(bm, faces)
    for f in faces:
        tags[f] = swatch


def rafter_ends(bm, tags, length, span, eave_z, along, over_side=OVERHANG, count=None, cx=0.0, cy=0.0):
    """Exposed rafter ends under the eaves on both long sides."""
    n = count or max(3, int(length / 1.2))
    t = math.tan(math.radians(PITCH))
    reach = over_side - 0.08

    def p(a, s, z):
        return (cx + a, cy + s, z) if along == "x" else (cx + s, cy + a, z)

    for i in range(n + 1):
        a = -length / 2 + i * length / n
        for s in (-1, 1):
            # Sloped along the underside of the roof slab, so the ends never poke through it.
            s0, s1 = s * span / 2, s * (span / 2 + reach)
            z0, z1 = eave_z - 0.02, eave_z - reach * t - 0.02
            hexa(bm, tags, [p(a - 0.07, s0, z0 - 0.16), p(a + 0.07, s0, z0 - 0.16), p(a + 0.07, s1, z1 - 0.16),
                            p(a - 0.07, s1, z1 - 0.16), p(a - 0.07, s0, z0), p(a + 0.07, s0, z0), p(a + 0.07, s1, z1),
                            p(a - 0.07, s1, z1)], "timber-dark")


def chimney(bm, tags, x, y, z0, z1, detail=True):
    box(bm, tags, (x - 0.4, y - 0.4, z0), (x + 0.4, y + 0.4, z1), "stone", top="rock-dark")
    if detail:
        box(bm, tags, (x - 0.5, y - 0.5, z1), (x + 0.5, y + 0.5, z1 + 0.1), "rock-dark", top=ROOF)
        box(bm, tags, (x - 0.2, y - 0.2, z1 + 0.1), (x + 0.2, y + 0.2, z1 + 0.35), "rock-dark")


def side_stair(bm, tags, side, wall_x, D, top_z, detail=True):
    """Exterior stair along a side wall from the front corner up to a landing and the entrance at top_z.
    Returns the landing centre along Y (where the side door goes)."""
    out = 1.0 if side == "right" else -1.0
    width = 1.1
    landing = 1.4
    steps = max(8, int(round(top_z / 0.19)))
    rise = top_z / steps
    run = 0.27
    y_start = -D / 2 + 0.2
    x0, x1 = sorted((wall_x, wall_x + out * width))
    for k in range(steps):
        y = y_start + k * run
        z = (k + 1) * rise
        if detail:
            box(bm, tags, (x0, y, z - 0.08), (x1, y + run, z), "rock-dark", top="stone")
    if not detail:
        hexa(bm, tags, [(x0, y_start, 0), (x1, y_start, 0), (x1, y_start + steps * run, top_z - 0.05),
                        (x0, y_start + steps * run, top_z - 0.05), (x0, y_start, 0.15), (x1, y_start, 0.15),
                        (x1, y_start + steps * run, top_z), (x0, y_start + steps * run, top_z)], "stone")
    y_land = y_start + steps * run
    box(bm, tags, (x0, y_land, top_z - 0.25), (x1, y_land + landing, top_z), "stone", top=ROOF)
    # stringer and posts under the landing
    xo = x1 if out > 0 else x0
    hexa(bm, tags, [(xo - 0.08, y_start, 0), (xo + 0.08, y_start, 0), (xo + 0.08, y_land, top_z - 0.25),
                    (xo - 0.08, y_land, top_z - 0.25), (xo - 0.08, y_start, 0.25), (xo + 0.08, y_start, 0.25),
                    (xo + 0.08, y_land, top_z), (xo - 0.08, y_land, top_z)], "timber-dark")
    box(bm, tags, (xo - 0.1, y_land + landing - 0.2, 0), (xo + 0.1, y_land + landing, top_z - 0.25), "stone")
    if detail:
        # hand rail along the stair and the landing
        hexa(bm, tags, [(xo - 0.04, y_start, 0.9), (xo + 0.04, y_start, 0.9), (xo + 0.04, y_land, top_z + 0.9),
                        (xo - 0.04, y_land, top_z + 0.9), (xo - 0.04, y_start, 1.0), (xo + 0.04, y_start, 1.0),
                        (xo + 0.04, y_land, top_z + 1.0), (xo - 0.04, y_land, top_z + 1.0)], "timber-dark")
        box(bm, tags, (xo - 0.04, y_land, top_z + 0.9), (xo + 0.04, y_land + landing, top_z + 1.0), "timber-dark")
        for y, z in ((y_start + 0.05, 0.0), (y_land, top_z), (y_land + landing - 0.05, top_z)):
            box(bm, tags, (xo - 0.04, y - 0.04, z), (xo + 0.04, y + 0.04, z + 1.0), "timber-dark")
    return y_land + landing / 2


# --- Heavy snow cap ---------------------------------------------------------------------------------------------


def roof_snow_cap(bm, tags, cx, cy, length, span, eave_z, along, pitch=PITCH, over_side=OVERHANG,
                  over_gable=OVERHANG, thick=ROOF_T, lod=0, front_extra=0.0):
    """Thick, rounded snow on both roof slopes: follows the roof top, overhangs the eaves by CAP_OVER with a
    drooping cornice and has soft gable ends (design §4)."""
    t = math.tan(math.radians(pitch))
    half = span / 2 + over_side
    top = eave_z + (span / 2) * t + thick          # roof top surface at the ridge
    low = top - half * t                           # roof top surface at the eave edge
    T = CAP_T
    cos = math.cos(math.radians(pitch))
    if lod == 0:
        nose = [(0.02, -0.02), (0.14, -0.12), (0.25, -0.06), (0.30, 0.08), (0.24, T * 0.75), (0.08, T / cos * 0.95)]
    else:
        nose = [(0.12, -0.08), (CAP_OVER, 0.1), (0.05, T / cos)]

    def side(sgn):
        pts = [(sgn * half, low)]
        for ds, dz in nose:
            pts.append((sgn * (half + ds), low + dz))
        return pts

    right = side(1)
    left = side(-1)
    ridge_top = top + T / cos + 0.04
    # Keep a consistent winding: bottom ridge -> right eave -> nose -> top ridge -> left nose -> left eave.
    profile = [(0.0, top), right[0]] + right[1:] + [(0.0, ridge_top)] + list(reversed(left[1:])) + [left[0]]

    def shrink(p, k, drop):
        return [(s * k, top + (z - top) * k - drop) for s, z in p]

    a0, a1 = -length / 2 - over_gable - front_extra, length / 2 + over_gable
    soft = 0.25
    stations = [(a0 - 0.05, shrink(profile, 0.92, 0.08)), (a0 + soft, profile), (a1 - soft, profile),
                (a1 + 0.05, shrink(profile, 0.92, 0.08))]
    if lod > 0:
        stations = [(a0, profile), (a1, profile)]
    return loft(bm, tags, stations, along, SNOW, cx, cy)


def snow_roll(bm, tags, seg, width=0.12, height=0.14, lod=0):
    """A rounded roll of snow on a rail top or window ledge. seg = (side, wall_pos, a0, a1, z_top, out)."""
    side, wall_pos, a0, a1, z, out = seg
    w = width / 2
    if lod == 0:
        prof = [(-w, 0), (w, 0), (w * 1.1, height * 0.45), (w * 0.6, height * 0.9), (0, height), (-w * 0.6, height * 0.9),
                (-w * 1.1, height * 0.45)]
    else:
        prof = [(-w, 0), (w, 0), (0, height)]
    o = OUT[side]
    if side in ("front", "back"):
        y = wall_pos + o.y * out
        stations = [(a0 + 0.03, [(s * 0.8, z + h * 0.7) for s, h in prof]), (a0 + 0.15, [(s, z + h) for s, h in prof]),
                    (a1 - 0.15, [(s, z + h) for s, h in prof]), (a1 - 0.03, [(s * 0.8, z + h * 0.7) for s, h in prof])]
        if lod > 0:
            stations = [stations[0], stations[-1]]
        return loft(bm, tags, stations, "x", SNOW, 0.0, y)
    x = wall_pos + o.x * out
    stations = [(a0 + 0.03, [(s * 0.8, z + h * 0.7) for s, h in prof]), (a0 + 0.15, [(s, z + h) for s, h in prof]),
                (a1 - 0.15, [(s, z + h) for s, h in prof]), (a1 - 0.03, [(s * 0.8, z + h * 0.7) for s, h in prof])]
    if lod > 0:
        stations = [stations[0], stations[-1]]
    return loft(bm, tags, stations, "y", SNOW, x, 0.0)


# --- objects --------------------------------------------------------------------------------------------------


def roof_material():
    mat = bpy.data.materials.get(ROOF_MATERIAL) or bpy.data.materials.new(ROOF_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    srgb = [int(ROOF_HEX[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    bsdf.inputs["Base Color"].default_value = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb] + [1.0]
    return mat


def finish(name, bm, tags, parent, collection=None):
    """Turns the bmesh into an object: palette UVs per face, roof faces in slot 1 (MogulApartmentRoof)."""
    swatches = [tags.get(f, "timber") for f in bm.faces]
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    (collection or bpy.context.scene.collection).objects.link(obj)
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


def review_stage(size=400.0, ground_hex="e8eef5"):
    """Sun, sky and a snowy ground plane for `look` reviews (not exported)."""
    scene = bpy.context.scene
    sun = bpy.data.objects.get("ReviewSun")
    if sun is None:
        sun = bpy.data.objects.new("ReviewSun", bpy.data.lights.new("ReviewSun", "SUN"))
        scene.collection.objects.link(sun)
    sun.data.energy = 4.0
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    world = scene.world or bpy.data.worlds.new("ReviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.55, 0.7, 0.9, 1.0)
    bg.inputs[1].default_value = 0.8
    ground = bpy.data.objects.get("ReviewGround")
    if ground is None:
        me = bpy.data.meshes.new("ReviewGround")
        h = size / 2
        me.from_pydata([(-h, -h, -0.02), (h, -h, -0.02), (h, h, -0.02), (-h, h, -0.02)], [], [(0, 1, 2, 3)])
        ground = bpy.data.objects.new("ReviewGround", me)
        scene.collection.objects.link(ground)
        mat = bpy.data.materials.new("ReviewGround")
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = [int(ground_hex[i:i + 2], 16) / 255.0 for i in (0, 2, 4)] + [1.0]
        me.materials.append(mat)
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        pass
    return sun, ground


def render_review(path, eye, target, lens=35.0, resolution=(1600, 900)):
    """Renders the scene from `eye` looking at `target` into a PNG (review images in art/)."""
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ReviewCamera")
    if cam is None:
        cam = bpy.data.objects.new("ReviewCamera", bpy.data.cameras.new("ReviewCamera"))
        scene.collection.objects.link(cam)
    cam.data.lens = lens
    cam.data.clip_end = 2000.0
    cam.location = eye
    direction = Vector(target) - Vector(eye)
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def set_roof_look(snow):
    """Review only: paints the roof slot white (Moderate) or slate (None); Unity swaps real materials."""
    mat = roof_material()
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    if snow:
        bsdf.inputs["Base Color"].default_value = (0.92, 0.95, 1.0, 1.0)


def empty(name, collection=None):
    root = bpy.data.objects.get(name)
    if root is None:
        root = bpy.data.objects.new(name, None)
        (collection or bpy.context.scene.collection).objects.link(root)
    return root
