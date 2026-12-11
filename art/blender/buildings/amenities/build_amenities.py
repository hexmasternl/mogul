"""The three guest amenities (assets-amenity-models design §2, task 1.1, amenity-models spec), built from the apartment
kit parts like the retail buildings (build_retail.py), with the report, review renders and the FBX export.

Headless (regenerates art/blender/buildings/amenities/amenities.blend):
    blender -b --factory-startup --python art/blender/buildings/amenities/build_amenities.py [-- --no-export --no-render]

Frame (Blender), as retail: X = width, Y = depth with the FRONT (forecourt, entrance) at -Y, Z up; the pivot is the
footprint centre at floor level. The export turns the meshes 180° about Z so the forecourt faces Unity +Z.

Each building is an empty "Amenity_<Kind>" with four children:
    Amenity_<Kind>_LOD0 / _LOD1                 body (palette + MogulBuildingRoof, remapped to BuildingRoof_{level})
    Amenity_<Kind>_SnowCap_LOD0 / _LOD1         Heavy snow cap (palette "snow")
The impostor is baked in Unity through the building impostor path (AmenityPrefabBuilder).

Designs (AmenityCatalogue.cs; footprint width x depth, forecourt included):
- Lift pass office 10 x 8: one-storey timber kiosk on a stone base, a deep canopy over two lit ticket windows and a
  narrow staff door, a blue sign with a white lift-pass card (punch hole, lanyard), a blade sign on the corner and a
  two-lane queue rail on the forecourt.
- Locker room 8 x 6: timber building whose front is mostly glazing showing three rows of coloured locker doors, a
  glass door at one end, a bench outside and a green sign with a white key.
- Toilet block 6 x 4: low timber block with two doors, a teal plate with a white pictogram beside each (one with a
  skirt), small high gable windows and a vent stack on the ridge.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix  # noqa: E402

import apartment_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402

k.ROOF_MATERIAL = "MogulBuildingRoof"  # the shared snow-collecting building roof slot
ROOF = k.ROOF
SNOW = k.SNOW

COLLECTION = "Amenities"
BLEND = os.path.join(HERE, "amenities.blend")
PASS_OFFICE, LOCKERS, TOILETS = "Amenity_PassOffice", "Amenity_Lockers", "Amenity_Toilets"
NAMES = (PASS_OFFICE, LOCKERS, TOILETS)
FOOTPRINT = {PASS_OFFICE: (10.0, 8.0), LOCKERS: (8.0, 6.0), TOILETS: (6.0, 4.0)}
BUDGET = {PASS_OFFICE: 2500, LOCKERS: 2500, TOILETS: 2500}  # LOD0 incl. Heavy cap; LOD1 within 30 %
REVIEW_X = {PASS_OFFICE: -14.0, LOCKERS: -2.0, TOILETS: 8.0}

# Body (walls): x half width, front wall y0, back wall y1, eave height.
BODY = {
    PASS_OFFICE: dict(hw=3.8, y0=-1.4, y1=3.2, eave=4.3),
    LOCKERS: dict(hw=3.3, y0=-1.4, y1=2.15, eave=3.65),
    TOILETS: dict(hw=2.5, y0=-1.0, y1=1.15, eave=2.8),
}
OVER_SIDE, OVER_GABLE, PITCH = 0.5, 0.45, 25.0
BASE = 0.5

PASS_SIGN, LOCKER_SIGN, TOILET_SIGN = "rental-blue", "cabin-green", "turquoise"
LOCKER_COLOURS = ("signal-red", "lemon", "turquoise", "rental-blue", "lime", "lift-orange", "pink")


# --- small parts -----------------------------------------------------------------------------------------------


def board(bm, tags, y0, ca, cz, half_w, half_h, swatch):
    """A sign board with a white rim on the front wall; returns the depth of its face."""
    k.wall_slab(bm, tags, "front", y0, ca, half_w + 0.08, cz - half_h - 0.08, cz + half_h + 0.08, 0.0, 0.06, "snow")
    k.wall_slab(bm, tags, "front", y0, ca, half_w, cz - half_h, cz + half_h, 0.06, 0.1, swatch)
    return 0.1


def mark(bm, tags, y0, d, a0, a1, z0, z1, swatch="snow"):
    """A flat mark part on a board face at depth d (x a0..a1, z z0..z1)."""
    k.wall_slab(bm, tags, "front", y0, (a0 + a1) / 2, (a1 - a0) / 2, z0, z1, d, d + 0.02, swatch)


def pass_sign(bm, tags, y0, ca, cz, half_w, half_h, detail):
    """Blue board with a white lift-pass card: a rounded card, a punch hole and a lanyard bar over it."""
    d = board(bm, tags, y0, ca, cz, half_w, half_h, PASS_SIGN)
    h = 2 * half_h
    cw, ch = 0.62 * h, 0.5 * h
    z0 = cz - h * 0.36
    mark(bm, tags, y0, d, ca - cw / 2, ca + cw / 2, z0, z0 + ch)
    if detail:  # rounded corners, the punch hole and stripe, the lanyard
        mark(bm, tags, y0, d, ca - cw / 2 - 0.04, ca + cw / 2 + 0.04, z0 + 0.04, z0 + ch - 0.04)
        mark(bm, tags, y0, d + 0.02, ca - 0.05 * h, ca + 0.05 * h, z0 + ch - 0.14 * h, z0 + ch - 0.06 * h, PASS_SIGN)
        mark(bm, tags, y0, d + 0.02, ca - cw * 0.38, ca + cw * 0.38, z0 + 0.1 * h, z0 + 0.16 * h, PASS_SIGN)
        for s in (-1, 1):
            mark(bm, tags, y0, d, ca + s * 0.12 * h - 0.025 * h, ca + s * 0.12 * h + 0.025 * h, z0 + ch, cz + half_h * 0.9)
        for s in (-1, 1):  # lettering bands either side of the card
            a = ca + s * (half_w * 0.62)
            mark(bm, tags, y0, d, a - half_w * 0.25, a + half_w * 0.25, cz + 0.04, cz + 0.04 + half_h * 0.35)
            mark(bm, tags, y0, d, a - half_w * 0.18, a + half_w * 0.18, cz - 0.04 - half_h * 0.35, cz - 0.04)
    else:
        mark(bm, tags, y0, d, ca - 0.025 * h, ca + 0.025 * h, z0 + ch, cz + half_h * 0.9)


def key_sign(bm, tags, y0, ca, cz, half_w, half_h, detail):
    """Green board with a white key: a ring, a shaft to the right and a bit hanging under its end."""
    d = board(bm, tags, y0, ca, cz, half_w, half_h, LOCKER_SIGN)
    h = 2 * half_h
    r = 0.26 * h  # ring outer half size
    rx = ca - 0.32 * h
    t = 0.07 * h
    mark(bm, tags, y0, d, rx - r, rx + r, cz + r - t, cz + r)
    mark(bm, tags, y0, d, rx - r, rx + r, cz - r, cz - r + t)
    mark(bm, tags, y0, d, rx - r, rx - r + t, cz - r, cz + r)
    mark(bm, tags, y0, d, rx + r - t, rx + r, cz - r, cz + r)
    mark(bm, tags, y0, d, rx + r, ca + 0.5 * h, cz - t / 2, cz + t / 2)  # shaft
    mark(bm, tags, y0, d, ca + 0.36 * h, ca + 0.5 * h, cz - 0.22 * h, cz)  # bit
    if detail:
        mark(bm, tags, y0, d, ca + 0.2 * h, ca + 0.28 * h, cz - 0.16 * h, cz)
        for s in (-1, 1):
            a = ca + s * (half_w * 0.7)
            if abs(a - ca) > 0.62 * h:
                mark(bm, tags, y0, d, a - half_w * 0.18, a + half_w * 0.18, cz + 0.04, cz + 0.04 + half_h * 0.35)
                mark(bm, tags, y0, d, a - half_w * 0.13, a + half_w * 0.13, cz - 0.04 - half_h * 0.35, cz - 0.04)


def person(bm, tags, y0, d, ca, z0, h, skirt, detail):
    """A white pictogram: head, body and legs; the skirt one has a trapezoid dress."""
    head = 0.16 * h
    mark(bm, tags, y0, d, ca - head / 2, ca + head / 2, z0 + h - head, z0 + h)
    if skirt:
        if detail:
            k.hexa(bm, tags, [(ca - 0.1 * h, y0 - d, z0 + h * 0.75), (ca + 0.1 * h, y0 - d, z0 + h * 0.75),
                              (ca + 0.1 * h, y0 - d - 0.02, z0 + h * 0.75), (ca - 0.1 * h, y0 - d - 0.02, z0 + h * 0.75),
                              (ca - 0.22 * h, y0 - d, z0 + h * 0.3), (ca + 0.22 * h, y0 - d, z0 + h * 0.3),
                              (ca + 0.22 * h, y0 - d - 0.02, z0 + h * 0.3), (ca - 0.22 * h, y0 - d - 0.02, z0 + h * 0.3)],
                   "snow")
        else:
            mark(bm, tags, y0, d, ca - 0.17 * h, ca + 0.17 * h, z0 + h * 0.3, z0 + h * 0.75)
        for s in (-1, 1):
            mark(bm, tags, y0, d, ca + s * 0.07 * h - 0.03 * h, ca + s * 0.07 * h + 0.03 * h, z0, z0 + h * 0.3)
    else:
        mark(bm, tags, y0, d, ca - 0.12 * h, ca + 0.12 * h, z0 + h * 0.4, z0 + h * 0.78)
        for s in (-1, 1):
            mark(bm, tags, y0, d, ca + s * 0.06 * h - 0.04 * h, ca + s * 0.06 * h + 0.04 * h, z0, z0 + h * 0.4)


def blade_sign(bm, tags, x, y0, z0, z1, depth, swatch):
    """A board standing out from the front wall on a bracket, so the mark reads from the side too."""
    k.box(bm, tags, (x - 0.04, y0 - 0.15, z1 + 0.05), (x + 0.04, y0 - depth - 0.1, z1 + 0.13), "rubber")
    k.box(bm, tags, (x - 0.06, y0 - 0.2, z0), (x + 0.06, y0 - depth, z1), swatch)
    k.box(bm, tags, (x - 0.07, y0 - depth + 0.25, (z0 + z1) / 2 - 0.15), (x + 0.07, y0 - 0.45, (z0 + z1) / 2 + 0.15), "snow")


def ticket_window(bm, tags, y0, ca, detail):
    """A lit ticket window with a dark frame and a counter sill that sticks out under it."""
    w, z0, z1 = 1.5, 1.05, 2.25
    k.wall_slab(bm, tags, "front", y0, ca, w / 2 + 0.12, z0 - 0.1, z1 + 0.12, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, ca, w / 2, z0, z1, 0.05, 0.07, "lit-warm")
    if detail:
        k.wall_slab(bm, tags, "front", y0, ca, 0.03, z0, z1, 0.07, 0.09, "timber-dark")
        k.wall_slab(bm, tags, "front", y0, ca, w / 2, z0 + 0.62 * (z1 - z0), z0 + 0.62 * (z1 - z0) + 0.04, 0.07, 0.09, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, ca, w / 2 + 0.2, z0 - 0.12, z0 - 0.02, 0.0, 0.45, "timber-light", top=ROOF)


def queue_rail(bm, tags, xs, y_near, y_far, detail):
    """Lane dividers running out from the ticket windows: a post at each end, a top rail and (LOD0) a mid rail."""
    for x in xs:
        for y in (y_near, y_far):
            k.box(bm, tags, (x - 0.05, y - 0.05, 0.0), (x + 0.05, y + 0.05, 1.05), "rubber")
        k.box(bm, tags, (x - 0.04, y_far, 0.95), (x + 0.04, y_near, 1.03), "rubber")
        if detail:
            k.box(bm, tags, (x - 0.035, y_far, 0.5), (x + 0.035, y_near, 0.56), "lift-yellow")


# --- buildings -------------------------------------------------------------------------------------------------


def shell(bm, tags, name, detail, gable_windows=True):
    """Forecourt, stone base, timber walls with corner posts, gable roof along X. Returns (roof kwargs, ridge z)."""
    b = BODY[name]
    fw, fd = FOOTPRINT[name]
    x0, x1, y0, y1, eave = -b["hw"], b["hw"], b["y0"], b["y1"], b["eave"]
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    k.box(bm, tags, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), "concrete")  # forecourt
    if detail:
        k.box(bm, tags, (-fw / 2, -fd / 2, 0.0), (fw / 2, -fd / 2 + 0.2, 0.12), "stone")
    k.box(bm, tags, (x0 - 0.06, y0 - 0.06, 0.0), (x1 + 0.06, y1 + 0.06, BASE), "stone", top="rock-dark")
    k.box(bm, tags, (x0, y0, BASE), (x1, y1, eave), "timber")
    if detail:
        for x in (x0, x1):
            for y in (y0, y1):
                k.box(bm, tags, (x - 0.1, y - 0.1, BASE), (x + 0.1, y + 0.1, eave), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=PITCH, over_side=OVER_SIDE,
                over_gable=OVER_GABLE)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    if detail:
        k.rafter_ends(bm, tags, W, D, eave, "x", over_side=OVER_SIDE, cx=0.0, cy=cy)
    if gable_windows:
        for side, pos in (("left", x0), ("right", x1)):
            k.window(bm, tags, side, pos, cy, 1.8, 0.9, 1.0, shutters=True, detail=detail)
    return roof, ridge


def back_windows(bm, tags, name, detail, count):
    b = BODY[name]
    x0, x1 = -b["hw"], b["hw"]
    for i in range(count):
        xx = x0 + (i + 0.5) * (x1 - x0) / count
        k.window(bm, tags, "back", b["y1"], xx, 1.8, 1.0, 1.1, shutters=False, detail=detail)


def pass_office(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = PASS_OFFICE
    roof, ridge = shell(bm, tags, name, detail)
    y0 = BODY[name]["y0"]
    # Staff door between the two ticket windows, all under one deep canopy that collects snow.
    k.door(bm, tags, "front", y0, 0.0, BASE, w=0.9, h=2.0, canopy=False, detail=detail)
    for x in (-2.0, 2.0):
        ticket_window(bm, tags, y0, x, detail)
    canopy_y = y0 - 1.6
    k.box(bm, tags, (-3.9, canopy_y, 2.62), (3.9, y0, 2.82), "timber-dark", top=ROOF)
    for x in (-3.75, 3.75):  # posts carrying the canopy's front edge
        k.box(bm, tags, (x - 0.08, canopy_y + 0.05, 0.0), (x + 0.08, canopy_y + 0.21, 2.62), "timber-dark")
    pass_sign(bm, tags, y0, 0.0, 3.4, 2.4, 0.4, detail)
    blade_sign(bm, tags, 3.95, y0, 3.0, 3.85, 0.85, PASS_SIGN)
    # Two lanes, one to each window: three dividers on the forecourt.
    queue_rail(bm, tags, (-3.1, -0.9, 0.9, 3.1) if detail else (-3.1, 0.0, 3.1), canopy_y + 0.25, -3.75, detail)
    back_windows(bm, tags, name, detail, 2)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    k.box(cap, cap_tags, (-3.85, canopy_y + 0.05, 2.82), (3.85, y0 - 0.05, 3.1), SNOW)  # canopy snow
    return bm, tags, cap, cap_tags


def lockers(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = LOCKERS
    roof, ridge = shell(bm, tags, name, detail)
    b = BODY[name]
    y0 = b["y0"]
    # Glazed front from the left corner to the door: lit interior, three rows of locker doors, frame and mullions.
    g0, g1, z0, z1 = -3.05, 1.55, 0.75, 2.7
    gc, gw = (g0 + g1) / 2, g1 - g0
    k.wall_slab(bm, tags, "front", y0, gc, gw / 2 + 0.1, z0 - 0.1, z1 + 0.1, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, gc, gw / 2, z0, z1, 0.05, 0.06, "lit-warm")
    rows, rh = 3, (z1 - z0 - 0.2) / 3
    for r in range(rows):
        rz0 = z0 + 0.1 + r * rh
        if detail:
            cols = int(gw / 0.42)
            cw = gw / cols
            for c in range(cols):
                a = g0 + (c + 0.5) * cw
                colour = LOCKER_COLOURS[(c + 2 * r) % len(LOCKER_COLOURS)]
                k.wall_slab(bm, tags, "front", y0, a, cw / 2 - 0.035, rz0 + 0.04, rz0 + rh - 0.04, 0.06, 0.075, colour)
                k.wall_slab(bm, tags, "front", y0, a + cw * 0.28, 0.025, rz0 + rh * 0.45, rz0 + rh * 0.6, 0.075, 0.085,
                            "steel")
        else:
            colour = LOCKER_COLOURS[(3 * r) % len(LOCKER_COLOURS)]
            k.wall_slab(bm, tags, "front", y0, gc, gw / 2 - 0.05, rz0 + 0.04, rz0 + rh - 0.04, 0.06, 0.075, colour)
    if detail:
        for i in range(1, 4):  # mullions in front of the glass
            k.wall_slab(bm, tags, "front", y0, g0 + i * gw / 4, 0.04, z0, z1, 0.085, 0.11, "timber-dark")
        k.wall_slab(bm, tags, "front", y0, gc, gw / 2, z1 - 0.05, z1, 0.085, 0.11, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, gc, gw / 2 + 0.16, z0 - 0.2, z0 - 0.1, 0.0, 0.22, "timber-dark", top=ROOF)
    # Glass door at the right end.
    k.wall_slab(bm, tags, "front", y0, 2.45, 0.6, BASE, 2.75, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, 2.45, 0.48, BASE, 2.62, 0.05, 0.08, "glass")
    if detail:
        k.wall_slab(bm, tags, "front", y0, 2.15, 0.03, 1.4, 1.75, 0.08, 0.12, "steel")
    key_sign(bm, tags, y0, -0.75, 3.1, 1.8, 0.24, detail)
    # Bench on the forecourt in front of the glazing.
    by = y0 - 0.75
    k.box(bm, tags, (-2.6, by - 0.22, 0.42), (-0.4, by + 0.22, 0.5), "timber-light")
    for x in (-2.45, -0.55):
        k.box(bm, tags, (x - 0.05, by - 0.18, 0.0), (x + 0.05, by + 0.18, 0.42), "timber-dark")
    if detail:
        k.box(bm, tags, (-2.6, by + 0.18, 0.5), (-0.4, by + 0.24, 0.9), "timber-light")
    back_windows(bm, tags, name, detail, 2)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


def toilets(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = TOILETS
    roof, ridge = shell(bm, tags, name, detail, gable_windows=False)
    b = BODY[name]
    y0, cy = b["y0"], (b["y0"] + b["y1"]) / 2
    for x, skirt in ((-1.2, False), (1.2, True)):
        k.door(bm, tags, "front", y0, x, BASE, w=0.9, h=1.95, canopy=False, detail=detail)
    # A teal plate with a white pictogram beside each door, large enough to read from the game camera.
    for x, skirt in ((-1.2, False), (1.2, True)):
        px = x - 0.85 if x < 0 else x + 0.85
        k.wall_slab(bm, tags, "front", y0, px, 0.3, 1.15, 2.05, 0.0, 0.05, "snow")
        k.wall_slab(bm, tags, "front", y0, px, 0.26, 1.19, 2.01, 0.05, 0.09, TOILET_SIGN)
        person(bm, tags, y0, 0.09, px, 1.28, 0.65, skirt, detail)
    # Small high windows on the gables.
    for side, pos in (("left", -b["hw"]), ("right", b["hw"])):
        k.window(bm, tags, side, pos, cy, 2.3, 0.6, 0.4, shutters=False, detail=detail)
    # Vent stack through the back slope near the ridge.
    vx, vy = 1.3, cy + 0.35
    k.box(bm, tags, (vx - 0.14, vy - 0.14, ridge - 0.3), (vx + 0.14, vy + 0.14, ridge + 0.75), "steel")
    if detail:
        k.box(bm, tags, (vx - 0.24, vy - 0.24, ridge + 0.75), (vx + 0.24, vy + 0.24, ridge + 0.82), "rock-dark", top=ROOF)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


MAKERS = {PASS_OFFICE: pass_office, LOCKERS: lockers, TOILETS: toilets}


# --- scene -----------------------------------------------------------------------------------------------------


def collection(name=COLLECTION):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def build_all():
    col = collection()
    for name in NAMES:
        root = k.empty(name, col)
        for lod in (0, 1):
            bm, tags, cap, cap_tags = MAKERS[name](lod)
            k.finish(f"{name}_LOD{lod}", bm, tags, root, col)
            k.finish(f"{name}_SnowCap_LOD{lod}", cap, cap_tags, root, col)
        root.location = (REVIEW_X[name], 0.0, 0.0)
    show(0, heavy=False)


def show(lod=0, heavy=False):
    for o in collection().objects:
        if o.type == "MESH":
            visible = o.name.endswith(f"_LOD{lod}") and (heavy or "_SnowCap_" not in o.name)
            o.hide_set(not visible)
            o.hide_render = not visible


def _bounds(obj, keep=None):
    me = obj.data
    pts = [me.vertices[i].co for p in me.polygons if keep is None or keep(p) for i in p.vertices]
    return [min(v[i] for v in pts) for i in range(3)], [max(v[i] for v in pts) for i in range(3)]


def report():
    lines, ok = [], True
    for name in NAMES:
        body0, body1 = bpy.data.objects[f"{name}_LOD0"], bpy.data.objects[f"{name}_LOD1"]
        cap0, cap1 = bpy.data.objects[f"{name}_SnowCap_LOD0"], bpy.data.objects[f"{name}_SnowCap_LOD1"]
        t0 = mb.triangles(body0) + mb.triangles(cap0)
        t1 = mb.triangles(body1) + mb.triangles(cap1)
        fw, fd = FOOTPRINT[name]
        budget = BUDGET[name]
        objs = (body0, cap0, body1, cap1)
        los, his = zip(*(_bounds(o) for o in objs))
        lo = [min(v[i] for v in los) for i in range(3)]
        hi = [max(v[i] for v in his) for i in range(3)]
        fits = lo[0] >= -fw / 2 - 1e-3 and hi[0] <= fw / 2 + 1e-3 and lo[1] >= -fd / 2 - 1e-3 and hi[1] <= fd / 2 + 1e-3
        rlo, rhi = _bounds(body0, lambda p: p.material_index == 1 and 0.3 < p.normal.z < 0.98 and p.area > 4.0)
        b = BODY[name]
        overhang = max(-b["hw"] - rlo[0], rhi[0] - b["hw"], b["y0"] - rlo[1], rhi[1] - b["y1"])
        mats = sorted({m.name for o in objs for m in o.data.materials})
        mats_ok = set(mats) <= {"MogulPalette", "MogulBuildingRoof"}
        good = (fits and overhang <= 1.2 + 1e-3 and t0 <= budget and t1 <= 0.3 * budget and abs(lo[2] + 0.25) < 1e-3
                and mats_ok)
        ok &= good
        lines.append(
            f"{name:20s} footprint {fw:.0f}x{fd:.0f}  x {lo[0]:+.2f}..{hi[0]:+.2f} y(front -) {lo[1]:+.2f}..{hi[1]:+.2f}"
            f"  {'fits' if fits else 'OUTSIDE'}  roof overhang {overhang:.2f} m  top {hi[2]:.2f} m  floor {lo[2]:+.2f}"
            f"  tris LOD0 {t0} (cap {mb.triangles(cap0)}) / {budget}  LOD1 {t1} / {int(0.3 * budget)} ({t1 / budget:.0%})"
            f"  materials {'+'.join(mats)}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export_all():
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for name in NAMES:
        root = bpy.data.objects[name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        meshes = [c.data for c in root.children]
        for me in meshes:
            me.transform(turn)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(name, os.path.join("Buildings", "Amenities")))
        finally:
            for me in meshes:
                me.transform(turn)
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


NEIGHBOURS = (  # (blend, root object, x): a slope-side rental and the rescue station beside the three
    (os.path.join(ART, "buildings", "retail", "retail.blend"), "Retail_SlopeSideRental", 21.0),
    (os.path.join(ART, "buildings", "services", "services.blend"), "Service_RescueStation", 37.0),
)


def append_neighbours():
    col = collection("AmenityReviewNeighbours")
    for path, root_name, x in NEIGHBOURS:
        if not os.path.exists(path):
            continue
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = [n for n in src.objects if n == root_name or n.startswith(root_name + "_")]
        for o in dst.objects:
            if o is None:
                continue
            col.objects.link(o)
            if o.name == root_name or o.parent is None:
                o.location = (x, 0.0, 0.0)
            if o.type == "MESH":
                o.hide_render = not o.name.endswith("_LOD0") or "_SnowCap_" in o.name
                o.hide_set(o.hide_render)
    return col


def remove_neighbours():
    col = bpy.data.collections.get("AmenityReviewNeighbours")
    if col is None:
        return
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def render_reviews():
    k.review_stage(size=500.0)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    out = []
    show(0, heavy=True)
    k.set_roof_look(True)
    out.append(k.render_review(os.path.join(HERE, "amenities_review.png"), (-12.0, -30.0, 14.0), (-3.0, 0.0, 1.8),
                               lens=30, resolution=(2000, 1000)))
    k.roof_material()
    show(0, heavy=False)
    out.append(k.render_review(os.path.join(HERE, "amenities_front.png"), (-3.0, -32.0, 2.8), (-3.0, 0.0, 2.0),
                               lens=30, resolution=(2000, 700)))
    # Default game camera (pitch 42°, vertical FOV 60°) at 150 m, Moderate look, LOD0, beside a slope-side rental and
    # the rescue station.
    append_neighbours()
    k.set_roof_look(True)
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    c = (11.0, -2.0, 2.0)
    eye = (c[0], c[1] - 150 * math.cos(pitch), c[2] + 150 * math.sin(pitch))
    out.append(k.render_review(os.path.join(HERE, "amenities_game_camera_150m.png"), eye, c, lens=lens,
                               resolution=(1920, 1080)))
    k.roof_material()
    remove_neighbours()
    show(0, heavy=False)
    return out


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    reset_scene()
    build_all()
    rep = report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in args:
        print("RENDERS", render_reviews())
    if "--no-export" not in args:
        print("EXPORTS", export_all())
    if "--no-save" not in args:
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
        print("SAVED", BLEND)


if __name__ == "__main__":
    main()
