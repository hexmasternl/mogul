"""The four retail designs (game-play-ski-rental-and-shop design §1, task 2.1, retail-models spec), built from the
apartment kit parts, with the report, review renders and the FBX export.

Headless (regenerates art/blender/buildings/retail/retail.blend):
    blender -b --factory-startup --python art/blender/buildings/retail/build_retail.py [-- --no-export --no-render]

Frame (Blender), as the service buildings: X = width, Y = depth with the FRONT (forecourt, entrance) at -Y, Z up; the
pivot is the footprint centre at floor level. Catalogue local z (Unity, front +Z) is Blender -y; the export turns the
meshes 180° about Z so the forecourt faces Unity +Z.

Each building is an empty "Retail_<Kind>" with four children:
    Retail_<Kind>_LOD0 / _LOD1                  body (palette + MogulBuildingRoof, remapped to BuildingRoof_{level})
    Retail_<Kind>_SnowCap_LOD0 / _LOD1          Heavy snow cap (palette "snow")
The impostor is baked in Unity through the apartment impostor path (RetailPrefabBuilder).

Designs (RetailCatalogue.cs; footprint width x depth, forecourt included):
- Ski rental 16 x 12 (village): plaster ground floor and timber upper storey on a stone base, a blue rental sign with
  white crossed skis over the door and windows, a blue blade sign on the corner, and a rack of skis and snowboards
  beside the entrance; 4.4 m forecourt.
- Slope-side rental 10 x 8: the one-storey timber sibling, same blue sign and rack, same slate roof.
- Sports shop 14 x 10 (village): two large lit shop windows with jackets on display either side of the door, a
  red-and-white striped awning over them and a red shop sign with a white shopping bag.
- Slope-side shop 8 x 6: the one-storey sibling with one shop window, the same awning and red sign.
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

COLLECTION = "Retail"
BLEND = os.path.join(HERE, "retail.blend")
SKI_RENTAL, SLOPE_RENTAL = "Retail_SkiRental", "Retail_SlopeSideRental"
SPORTS_SHOP, SLOPE_SHOP = "Retail_SportsShop", "Retail_SlopeSideShop"
NAMES = (SKI_RENTAL, SLOPE_RENTAL, SPORTS_SHOP, SLOPE_SHOP)
FOOTPRINT = {SKI_RENTAL: (16.0, 12.0), SLOPE_RENTAL: (10.0, 8.0), SPORTS_SHOP: (14.0, 10.0), SLOPE_SHOP: (8.0, 6.0)}
BUDGET = {SKI_RENTAL: 4000, SLOPE_RENTAL: 2500, SPORTS_SHOP: 4000, SLOPE_SHOP: 2500}  # LOD0 incl. Heavy cap
REVIEW_X = {SKI_RENTAL: -27.0, SLOPE_RENTAL: -11.0, SPORTS_SHOP: 3.0, SLOPE_SHOP: 16.0}

# Body (walls) per design: x half width, front wall y0, back wall y1, eave height, storeys (1 = timber only).
BODY = {
    SKI_RENTAL: dict(hw=6.6, y0=-1.6, y1=5.0, eave=5.4, storeys=2),
    SLOPE_RENTAL: dict(hw=4.0, y0=-1.0, y1=3.1, eave=3.4, storeys=1),
    SPORTS_SHOP: dict(hw=5.8, y0=-1.2, y1=4.1, eave=5.2, storeys=2),
    SLOPE_SHOP: dict(hw=3.3, y0=-0.6, y1=2.15, eave=3.2, storeys=1),
}
OVER_SIDE, OVER_GABLE, PITCH = 0.5, 0.45, 25.0

RENTAL_SIGN, SHOP_SIGN = "rental-blue", "signal-red"
SKI_COLOURS = ("lemon", "signal-red", "turquoise", "rental-blue", "lime", "snow", "pink", "navy", "lift-orange")
BOARD_COLOURS = ("rubber", "turquoise", "lemon", "pink")
JACKET_COLOURS = ("signal-red", "turquoise", "lemon", "navy", "lime", "pink")


# --- small parts -----------------------------------------------------------------------------------------------


def wall_bar(bm, tags, side, wall_pos, ca, cz, length, width, angle, d0, d1, swatch):
    """A flat bar on a wall, rotated by `angle` degrees in the wall plane (crossed skis, bag handle)."""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    quad = [(-length / 2, -width / 2), (length / 2, -width / 2), (length / 2, width / 2), (-length / 2, width / 2)]
    pts = [(ca + u * c - w * s, cz + u * s + w * c) for u, w in quad]
    out = k.OUT[side]
    corners = []
    for d in (d0, d1):
        for a, z in pts:
            corners.append((a, wall_pos + out.y * d, z) if side in ("front", "back") else (wall_pos + out.x * d, a, z))
    return k.hexa(bm, tags, corners, swatch)


def rental_sign(bm, tags, y0, ca, cz, half_w, half_h, detail):
    """Blue board with a white rim, white crossed skis and a short white band either side (the rental mark)."""
    k.wall_slab(bm, tags, "front", y0, ca, half_w + 0.08, cz - half_h - 0.08, cz + half_h + 0.08, 0.0, 0.06, "snow")
    k.wall_slab(bm, tags, "front", y0, ca, half_w, cz - half_h, cz + half_h, 0.06, 0.1, RENTAL_SIGN)
    size = 2 * half_h * 0.95
    for ang in (65.0, 115.0):
        wall_bar(bm, tags, "front", y0, ca, cz, size, 0.16 * size, ang, 0.1, 0.12, "snow")
    if detail:  # "lettering" bands either side of the skis
        for s in (-1, 1):
            a = ca + s * (half_w * 0.55 + 0.1)
            k.wall_slab(bm, tags, "front", y0, a, half_w * 0.3, cz + 0.04, cz + 0.04 + half_h * 0.35, 0.1, 0.12, "snow")
            k.wall_slab(bm, tags, "front", y0, a, half_w * 0.22, cz - 0.04 - half_h * 0.35, cz - 0.04, 0.1, 0.12, "snow")


def shop_sign(bm, tags, y0, ca, cz, half_w, half_h, detail):
    """Red board with a white rim and a white shopping bag (the shop mark), white bands either side."""
    k.wall_slab(bm, tags, "front", y0, ca, half_w + 0.08, cz - half_h - 0.08, cz + half_h + 0.08, 0.0, 0.06, "snow")
    k.wall_slab(bm, tags, "front", y0, ca, half_w, cz - half_h, cz + half_h, 0.06, 0.1, SHOP_SIGN)
    h = 2 * half_h
    bag_w, bag_h = 0.5 * h, 0.5 * h
    z0 = cz - h * 0.38
    k.wall_slab(bm, tags, "front", y0, ca, bag_w / 2, z0, z0 + bag_h, 0.1, 0.12, "snow")
    hz = z0 + bag_h
    if detail:  # handle: two posts and a top bar
        for s in (-1, 1):
            k.wall_slab(bm, tags, "front", y0, ca + s * bag_w * 0.25, 0.035 * h, hz, hz + 0.2 * h, 0.1, 0.12, "snow")
        k.wall_slab(bm, tags, "front", y0, ca, bag_w * 0.25 + 0.035 * h, hz + 0.2 * h, hz + 0.27 * h, 0.1, 0.12, "snow")
        for s in (-1, 1):
            a = ca + s * (half_w * 0.55 + 0.1)
            k.wall_slab(bm, tags, "front", y0, a, half_w * 0.3, cz + 0.04, cz + 0.04 + half_h * 0.35, 0.1, 0.12, "snow")
            k.wall_slab(bm, tags, "front", y0, a, half_w * 0.22, cz - 0.04 - half_h * 0.35, cz - 0.04, 0.1, 0.12, "snow")
    else:
        k.wall_slab(bm, tags, "front", y0, ca, bag_w * 0.25 + 0.035 * h, hz, hz + 0.25 * h, 0.1, 0.12, "snow")


def blade_sign(bm, tags, x, y0, z0, z1, depth, swatch):
    """A board standing out from the front wall on a bracket, so the mark reads from the side too."""
    k.box(bm, tags, (x - 0.04, y0 - 0.15, z1 + 0.05), (x + 0.04, y0 - depth - 0.1, z1 + 0.13), "rubber")
    k.box(bm, tags, (x - 0.06, y0 - 0.2, z0), (x + 0.06, y0 - depth, z1), swatch)


def leaning(bm, tags, x, w, y_foot, y_top, z_top, swatch, t=0.04):
    """A ski or board leaning back against the rack rail: foot on the ground at y_foot, tip at (y_top, z_top)."""
    k.hexa(bm, tags, [(x - w / 2, y_foot - t, 0.02), (x + w / 2, y_foot - t, 0.02), (x + w / 2, y_foot, 0.02),
                      (x - w / 2, y_foot, 0.02), (x - w / 2, y_top - t, z_top), (x + w / 2, y_top - t, z_top),
                      (x + w / 2, y_top, z_top), (x - w / 2, y_top, z_top)], swatch)


def ski_rack(bm, tags, x0, x1, y0, detail, seed=0):
    """Rack against the front wall (y0) from x0 to x1: two posts, a rail, skis and snowboards leaning on it."""
    rail_y, rail_z = y0 - 0.35, 1.45
    for x in (x0, x1):
        k.box(bm, tags, (x - 0.06, rail_y - 0.06, 0.0), (x + 0.06, rail_y + 0.06, rail_z + 0.1), "timber-dark")
    k.box(bm, tags, (x0, rail_y - 0.05, rail_z - 0.04), (x1, rail_y + 0.05, rail_z + 0.06), "timber-dark")
    if not detail:  # a few broad coloured panels stand for the row of skis
        n = max(2, int((x1 - x0) / 1.2))
        step = (x1 - x0) / n
        for i in range(n):
            c = x0 + (i + 0.5) * step
            leaning(bm, tags, c, step * 0.8, y0 - 0.95, rail_y - 0.06, 1.7, SKI_COLOURS[(i + seed) % len(SKI_COLOURS)], t=0.05)
        return
    k.box(bm, tags, (x0, rail_y - 0.05, 0.3), (x1, rail_y + 0.05, 0.38), "timber-dark")  # foot rail
    x, i = x0 + 0.22, seed
    while x < x1 - 0.15:
        board = i % 4 == 3
        if board:
            w = 0.28
            x += 0.08
            leaning(bm, tags, x + w / 2, w, y0 - 0.85, rail_y - 0.06, 1.5, BOARD_COLOURS[(i // 4) % len(BOARD_COLOURS)], t=0.03)
            x += w + 0.16
        else:  # a pair of skis
            colour = SKI_COLOURS[i % len(SKI_COLOURS)]
            for dx in (0.0, 0.11):
                leaning(bm, tags, x + dx + 0.04, 0.08, y0 - 0.95, rail_y - 0.06, 1.75, colour, t=0.025)
            x += 0.36
        i += 1


def shop_window(bm, tags, y0, ca, w, z0, z1, detail, seed=0):
    """A large shop window: dark frame, warm lit interior with jackets on display, mullions and a sill."""
    k.wall_slab(bm, tags, "front", y0, ca, w / 2 + 0.12, z0 - 0.12, z1 + 0.12, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, ca, w / 2, z0, z1, 0.05, 0.07, "lit-warm")
    if detail:
        n = max(2, int(w / 0.75))
        for i in range(n):  # jackets: a body and short sleeves
            a = ca - w / 2 + (i + 0.5) * w / n
            colour = JACKET_COLOURS[(i + seed) % len(JACKET_COLOURS)]
            zc = z0 + (z1 - z0) * 0.42
            k.wall_slab(bm, tags, "front", y0, a, 0.17, zc - 0.35, zc + 0.3, 0.07, 0.085, colour)
            k.wall_slab(bm, tags, "front", y0, a, 0.27, zc + 0.1, zc + 0.3, 0.07, 0.085, colour)
        k.wall_slab(bm, tags, "front", y0, ca, w / 2, z0, z0 + 0.35, 0.07, 0.085, "timber-light")  # display shelf
        for i in range(1, 3):  # mullions
            k.wall_slab(bm, tags, "front", y0, ca - w / 2 + i * w / 3, 0.04, z0, z1, 0.085, 0.11, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, ca, w / 2 + 0.16, z0 - 0.2, z0 - 0.1, 0.0, 0.22, "timber-dark", top=ROOF)


def awning(bm, tags, y0, ca, w, z_top, depth, drop, detail):
    """Red-and-white striped canvas awning over a shop window, sloping down and out from the wall."""
    stripes = max(3, int(w / 0.5)) if detail else 1
    step = w / stripes
    for i in range(stripes):
        a0 = ca - w / 2 + i * step
        a1 = a0 + step
        swatch = SHOP_SIGN if (i % 2 == 0 or not detail) else "snow"
        k.hexa(bm, tags, [(a0, y0, z_top - 0.06), (a1, y0, z_top - 0.06), (a1, y0 - depth, z_top - drop - 0.06),
                          (a0, y0 - depth, z_top - drop - 0.06), (a0, y0, z_top), (a1, y0, z_top),
                          (a1, y0 - depth, z_top - drop), (a0, y0 - depth, z_top - drop)], swatch)
    # valance along the front edge
    k.box(bm, tags, (ca - w / 2, y0 - depth - 0.03, z_top - drop - 0.32), (ca + w / 2, y0 - depth + 0.01, z_top - drop),
          SHOP_SIGN)


# --- buildings -------------------------------------------------------------------------------------------------


def shell(bm, tags, name, detail):
    """Stone base, plaster ground floor (two-storey designs) and timber walls, gable roof along X, forecourt.
    Returns (roof kwargs, ridge z)."""
    b = BODY[name]
    fw, fd = FOOTPRINT[name]
    x0, x1, y0, y1, eave = -b["hw"], b["hw"], b["y0"], b["y1"], b["eave"]
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    k.box(bm, tags, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), "concrete")  # forecourt
    if detail:  # kerb along the front edge of the forecourt
        k.box(bm, tags, (-fw / 2, -fd / 2, 0.0), (fw / 2, -fd / 2 + 0.2, 0.12), "stone")
    base = 0.7 if b["storeys"] == 2 else 0.5
    k.box(bm, tags, (x0 - 0.06, y0 - 0.06, 0.0), (x1 + 0.06, y1 + 0.06, base), "stone", top="rock-dark")
    if b["storeys"] == 2:
        k.box(bm, tags, (x0, y0, base), (x1, y1, 3.2), "plaster")
        k.box(bm, tags, (x0, y0, 3.2), (x1, y1, eave), "timber")
        if detail:
            k.box(bm, tags, (x0 - 0.06, y0 - 0.06, 3.1), (x1 + 0.06, y1 + 0.06, 3.25), "timber-dark")
    else:
        k.box(bm, tags, (x0, y0, base), (x1, y1, eave), "timber")
        if detail:  # corner posts
            for x in (x0, x1):
                for y in (y0, y1):
                    k.box(bm, tags, (x - 0.1, y - 0.1, base), (x + 0.1, y + 0.1, eave), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=PITCH, over_side=OVER_SIDE,
                over_gable=OVER_GABLE)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    if detail:
        k.rafter_ends(bm, tags, W, D, eave, "x", over_side=OVER_SIDE, cx=0.0, cy=cy)
    return roof, ridge


def gable_and_back_windows(bm, tags, name, detail, ridge):
    b = BODY[name]
    x0, x1, y0, y1, eave = -b["hw"], b["hw"], b["y0"], b["y1"], b["eave"]
    cy = (y0 + y1) / 2
    two = b["storeys"] == 2
    for side, pos in (("left", x0), ("right", x1)):
        if two:
            for yy in (cy - 1.4, cy + 1.4):
                k.window(bm, tags, side, pos, yy, 1.9, 1.0, 1.2, shutters=False, detail=detail)
            k.window(bm, tags, side, pos, cy, eave + 0.9, 0.9, 1.0, shutters=True, detail=detail)
        else:
            k.window(bm, tags, side, pos, cy, 1.8, 0.9, 1.0, shutters=True, detail=detail)
    step = 2.6 if two else 2.4
    n = max(1, int((x1 - x0 - 1.0) / step))
    for i in range(n):
        xx = x0 + (i + 0.5) * (x1 - x0) / n
        k.window(bm, tags, "back", y1, xx, 1.9, 1.0, 1.2, shutters=False, detail=detail)
        if two:
            k.window(bm, tags, "back", y1, xx, 4.3, 1.0, 1.0, shutters=True, detail=detail)


def ski_rental(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = SKI_RENTAL
    roof, ridge = shell(bm, tags, name, detail)
    b = BODY[name]
    y0 = b["y0"]
    # Entrance: double glass door under a canopy, two windows to its left, the rack to its right.
    k.wall_slab(bm, tags, "front", y0, -0.8, 1.1, 0.0, 2.6, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, -0.8, 0.95, 0.0, 2.45, 0.05, 0.08, "glass")
    if detail:
        k.wall_slab(bm, tags, "front", y0, -0.8, 0.03, 0.0, 2.45, 0.08, 0.1, "timber-dark")
    k.box(bm, tags, (-2.3, y0 - 1.3, 2.75), (0.7, y0, 2.95), "timber-dark", top=ROOF)  # canopy, collects snow
    for x in (-4.9, -3.1):
        k.window(bm, tags, "front", y0, x, 1.75, 1.2, 1.4, shutters=False, detail=detail)
    ski_rack(bm, tags, 1.1, 6.1, y0, detail)
    rental_sign(bm, tags, y0, -2.0, 3.95, 3.6, 0.6, detail)
    k.window(bm, tags, "front", y0, 3.6, 4.2, 1.0, 1.0, shutters=True, detail=detail)  # upper storey, right of the sign
    blade_sign(bm, tags, 6.25, y0, 3.4, 4.5, 1.1, RENTAL_SIGN)
    gable_and_back_windows(bm, tags, name, detail, ridge)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    k.box(cap, cap_tags, (-2.25, y0 - 1.25, 2.95), (0.65, y0 - 0.05, 3.25), SNOW)  # canopy snow
    return bm, tags, cap, cap_tags


def slope_side_rental(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = SLOPE_RENTAL
    roof, ridge = shell(bm, tags, name, detail)
    y0 = BODY[name]["y0"]
    k.door(bm, tags, "front", y0, -1.5, 0.0, w=1.2, h=2.2, canopy=False, detail=detail)
    k.window(bm, tags, "front", y0, -3.1, 1.6, 0.9, 1.1, shutters=False, detail=detail)
    ski_rack(bm, tags, 0.2, 3.6, y0, detail, seed=2)
    rental_sign(bm, tags, y0, -1.9, 2.82, 1.7, 0.38, detail)
    blade_sign(bm, tags, 3.7, y0, 2.2, 3.0, 0.85, RENTAL_SIGN)
    gable_and_back_windows(bm, tags, name, detail, ridge)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


def sports_shop(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = SPORTS_SHOP
    roof, ridge = shell(bm, tags, name, detail)
    y0 = BODY[name]["y0"]
    # Door in the middle, a large shop window either side, one long awning over all three.
    k.wall_slab(bm, tags, "front", y0, 0.0, 0.85, 0.0, 2.5, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, 0.0, 0.7, 0.0, 2.35, 0.05, 0.08, "glass")
    for i, x in enumerate((-3.3, 3.3)):
        shop_window(bm, tags, y0, x, 3.7, 0.55, 2.55, detail, seed=3 * i)
    awning(bm, tags, y0, 0.0, 11.0, 3.1, 1.1, 0.4, detail)
    shop_sign(bm, tags, y0, 0.0, 4.05, 2.6, 0.62, detail)
    blade_sign(bm, tags, -5.45, y0, 3.5, 4.6, 1.1, SHOP_SIGN)
    gable_and_back_windows(bm, tags, name, detail, ridge)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


def slope_side_shop(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    name = SLOPE_SHOP
    roof, ridge = shell(bm, tags, name, detail)
    y0 = BODY[name]["y0"]
    shop_window(bm, tags, y0, -1.0, 2.8, 0.55, 2.25, detail, seed=1)
    k.door(bm, tags, "front", y0, 1.9, 0.0, w=1.0, h=2.15, canopy=False, detail=detail)
    awning(bm, tags, y0, -1.0, 3.2, 2.62, 1.0, 0.4, detail)
    shop_sign(bm, tags, y0, 1.9, 2.75, 0.95, 0.32, detail)
    gable_and_back_windows(bm, tags, name, detail, ridge)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


MAKERS = {SKI_RENTAL: ski_rental, SLOPE_RENTAL: slope_side_rental, SPORTS_SHOP: sports_shop, SLOPE_SHOP: slope_side_shop}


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
        # Main roof slabs only (canopies and sills are not the roof overhang).
        rlo, rhi = _bounds(body0, lambda p: p.material_index == 1 and 0.3 < p.normal.z < 0.98 and p.area > 4.0)
        b = BODY[name]
        overhang = max(-b["hw"] - rlo[0], rhi[0] - b["hw"], b["y0"] - rlo[1], rhi[1] - b["y1"])
        mats = sorted({m.name for o in objs for m in o.data.materials})
        mats_ok = set(mats) <= {"MogulPalette", "MogulBuildingRoof"}
        good = (fits and overhang <= 1.2 + 1e-3 and t0 <= budget and t1 <= 0.3 * budget and abs(lo[2] + 0.25) < 1e-3
                and mats_ok)
        ok &= good
        lines.append(
            f"{name:24s} footprint {fw:.0f}x{fd:.0f}  x {lo[0]:+.2f}..{hi[0]:+.2f} y(front -) {lo[1]:+.2f}..{hi[1]:+.2f}"
            f"  {'fits' if fits else 'OUTSIDE'}  roof overhang {overhang:.2f} m  top {hi[2]:.2f} m  door front"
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
            paths.append(mb.export_fbx(name, os.path.join("Buildings", "Retail")))
        finally:
            for me in meshes:
                me.transform(turn)
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


NEIGHBOURS = (  # (blend, root object, x): a rescue station and the ski school beside the four, for the side-by-side
    (os.path.join(ART, "buildings", "services", "services.blend"), "Service_RescueStation", 30.0),
    (os.path.join(ART, "services", "ski-school", "school.blend"), "SkiSchool", 48.0),
)


def append_neighbours():
    col = collection("RetailReviewNeighbours")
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
    col = bpy.data.collections.get("RetailReviewNeighbours")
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
    out.append(k.render_review(os.path.join(HERE, "retail_review.png"), (-14.0, -46.0, 20.0), (-5.0, 0.0, 2.5),
                               lens=30, resolution=(2000, 1000)))
    k.roof_material()
    show(0, heavy=False)
    out.append(k.render_review(os.path.join(HERE, "retail_front.png"), (-5.0, -48.0, 4.0), (-5.0, 0.0, 3.0),
                               lens=30, resolution=(2000, 700)))
    # Default game camera (pitch 42°, vertical FOV 60°) at 150 m, Moderate look, LOD0, with the rescue station and
    # the ski school beside the four retail designs.
    append_neighbours()
    k.set_roof_look(True)
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    c = (10.0, -2.0, 2.0)
    eye = (c[0], c[1] - 150 * math.cos(pitch), c[2] + 150 * math.sin(pitch))
    out.append(k.render_review(os.path.join(HERE, "retail_game_camera_150m.png"), eye, c, lens=lens,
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
