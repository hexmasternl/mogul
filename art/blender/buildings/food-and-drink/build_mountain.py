"""The four mountain venues (assets-restaurants-and-bars design §4, task 3.3): Alpine hut, Panorama restaurant,
Mountain lodge and Apres-ski dancing, each with a level terrace deck in front (-Y in Blender, +Z in Unity), railings,
furniture and parasols; the dancing has long tables, an outdoor DJ booth and string lights. The floor and the deck
are at z = 0 on a timber beam frame; the poles are drawn instanced in Unity (task 4.2).

Imported by build_food_and_drink.py. Each maker returns (body bmesh, tags, Heavy cap bmesh, cap tags).
"""
import math

import bmesh

import venue_kit as v
from venue_kit import ROOF, SNOW, Frame, box, door, gable_roof, gable_wall, wall_slab, window

HUT, PANORAMA, LODGE, DANCING = ("Venue_AlpineHut", "Venue_PanoramaRestaurant", "Venue_MountainLodge",
                                 "Venue_ApresSkiDancing")
FRAMES = {HUT: Frame(12, 10, 12, 8), PANORAMA: Frame(20, 14, 20, 10), LODGE: Frame(28, 16, 28, 12),
          DANCING: Frame(16, 12, 24, 14)}
BUDGET = 30000


def terrace_railing(bm, tags, f, detail, glass=False, front_gap=None):
    """Railing on the open sides of the terrace: front, both sides, and the back edge beside a narrower building."""
    xr, y0, y1 = f.tw / 2 - 0.15, f.ty0 + 0.15, f.ty1
    segs = []
    if front_gap:  # an opening for the steps
        segs += [((-xr, y0), (front_gap[0], y0)), ((front_gap[1], y0), (xr, y0))]
    else:
        segs.append(((-xr, y0), (xr, y0)))
    segs += [((-xr, y0), (-xr, y1)), ((xr, y0), (xr, y1))]
    if f.tw > f.bw + 0.5:
        segs += [((-xr, y1 - 0.15), (-f.bw / 2, y1 - 0.15)), ((f.bw / 2, y1 - 0.15), (xr, y1 - 0.15))]
    v.railing(bm, tags, segs, detail, glass=glass)


def log_walls(bm, tags, x0, y0, x1, y1, z0, z1, detail):
    box(bm, tags, (x0, y0, z0), (x1, y1, z1), "timber")
    if detail:
        n = int((z1 - z0) / 0.4)
        for i in range(1, n):
            z = z0 + i * (z1 - z0) / n
            box(bm, tags, (x0 - 0.04, y0 - 0.04, z - 0.03), (x1 + 0.04, y1 + 0.04, z + 0.03), "timber-dark")
        for x in (x0, x1):  # log ends at the corners
            for y in (y0, y1):
                box(bm, tags, (x - 0.15, y - 0.15, z0), (x + 0.15, y + 0.15, z1), "timber-dark")


def alpine_hut(lod):
    """Small log hut with a shingle roof and a chimney; terrace with picnic tables and parasols."""
    d = lod == 0
    f = FRAMES[HUT]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    D, cy, eave = y1 - y0, (y0 + y1) / 2, 3.0
    v.substructure(bm, tags, f, d)
    log_walls(bm, tags, x0, y0, x1, y1, 0.0, eave, d)
    roof = dict(cx=0.0, cy=cy, length=x1 - x0, span=D, eave_z=eave, along="x", pitch=32.0, over_side=0.6,
                over_gable=0.5)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    door(bm, tags, "front", y0, 2.6, 0.0, w=1.0, h=2.1, canopy=False, detail=d)
    for x in (-3.4, -0.8):
        window(bm, tags, "front", y0, x, 1.6, 0.9, 0.9, shutters=True, detail=d)
    for side, pos in (("left", x0), ("right", x1)):
        window(bm, tags, side, pos, cy, 1.6, 0.9, 0.9, shutters=True, detail=d)
        window(bm, tags, side, pos, cy, 4.2, 0.6, 0.6, shutters=False, detail=d)
    window(bm, tags, "back", y1, 0.0, 1.6, 0.9, 0.9, shutters=True, detail=d)
    wall_slab(bm, tags, "front", y0, 2.6, 0.9, 2.35, 2.75, 0.0, 0.08, "hay")
    t = math.tan(math.radians(32.0))
    v.chimney(bm, tags, -3.0, cy + 2.0, eave + (D / 2 - 2.0) * t - 0.3, ridge + 1.0, detail=d)
    if d:  # firewood stack under the eaves
        box(bm, tags, (x1 - 0.1, y0 + 1.0, 0.0), (x1 + 0.25, y0 + 3.5, 1.4), "bark", top="larch-twig")
    # Terrace: 4 picnic tables with parasols.
    terrace_railing(bm, tags, f, d)
    for x in (-3.0, 3.0):
        for y in (-3.4, -6.6):
            v.table_set(bm, tags, x, y, 2.2, d)
            v.parasol(bm, tags, x, y, 1.5, d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def panorama(lod):
    """Modern timber-and-glass building, fully glazed front under a shallow roof; glass-railed terrace with
    tables, chairs and parasols."""
    d = lod == 0
    f = FRAMES[PANORAMA]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    D, cy, eave = y1 - y0, (y0 + y1) / 2, 5.2
    v.substructure(bm, tags, f, d)
    box(bm, tags, (x0, y0 + 0.4, 0.0), (x1, y1, eave), "timber-light")
    if d:  # vertical cladding battens on the sides and back
        for side, pos, a0, a1 in (("left", x0, y0 + 0.4, y1), ("right", x1, y0 + 0.4, y1), ("back", y1, x0, x1)):
            n = int((a1 - a0) / 0.8)
            for i in range(1, n):
                wall_slab(bm, tags, side, pos, a0 + i * (a1 - a0) / n, 0.04, 0.0, eave, 0.0, 0.04, "timber")
    # Glazed front: one glass face with slim steel mullions and a transom.
    box(bm, tags, (x0, y0, 0.0), (x1, y0 + 0.4, eave), "glass")
    n = 10 if d else 4
    for i in range(n + 1):
        x = x0 + i * (x1 - x0) / n
        box(bm, tags, (x - 0.07, y0 - 0.04, 0.0), (x + 0.07, y0 + 0.1, eave), "detachable-steel")
    box(bm, tags, (x0, y0 - 0.04, 2.9), (x1, y0 + 0.1, 3.05), "detachable-steel")
    for side, pos in (("left", x0), ("right", x1)):  # glazed corners
        wall_slab(bm, tags, side, pos, y0 + 2.0, 1.6, 0.3, eave - 0.3, 0.0, 0.03, "glass")
    roof = dict(cx=0.0, cy=cy, length=x1 - x0, span=D, eave_z=eave, along="x", pitch=12.0, over_side=1.8,
                over_gable=0.6, thick=0.3)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=False)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber-light")
    box(bm, tags, (5.0, y1 - 3.0, ridge - 0.5), (5.5, y1 - 2.5, ridge + 1.6), "steel")
    door(bm, tags, "back", y1, -6.0, 0.0, canopy=False, detail=d)
    # Name board along the front eave: dark with warm letters.
    wall_slab(bm, tags, "front", y0 - 0.05, 0.0, 4.0, 3.2, 3.8, 0.0, 0.08, "timber-dark")
    for i in range(8 if d else 1):
        x = -3.15 + i * 0.9 if d else 0.0
        wall_slab(bm, tags, "front", y0 - 0.05, x, 0.3 if d else 3.5, 3.33, 3.67, 0.08, 0.1, "lit-warm")
    # Terrace: glass railing, 8 tables with chairs, 8 parasols.
    terrace_railing(bm, tags, f, d, glass=True)
    for x in (-7.0, -2.4, 2.4, 7.0):
        for y in (-4.6, -8.8):
            v.table_set(bm, tags, x, y, 1.0, d, chairs=True)
            v.parasol(bm, tags, x, y, 1.8, d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def mountain_lodge(lod):
    """Large stone-and-timber lodge: a tall main block with a bell tower and a lower gabled wing; big terrace with
    tables, benches, parasols and deck chairs."""
    d = lod == 0
    f = FRAMES[LODGE]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    D, cy = y1 - y0, (y0 + y1) / 2
    split = 4.0
    v.substructure(bm, tags, f, d)
    # Main block: stone ground floor, timber upper floor, roof along X.
    eave = 7.0
    box(bm, tags, (x0, y0, 0.0), (split, y1, 3.4), "stone")
    box(bm, tags, (x0, y0, 3.4), (split, y1, eave), "timber")
    if d:
        box(bm, tags, (x0 - 0.06, y0 - 0.06, 3.3), (split, y1 + 0.06, 3.5), "timber-dark")
    mroof = dict(cx=(x0 + split) / 2, cy=cy, length=split - x0, span=D, eave_z=eave, along="x", pitch=28.0,
                 over_side=0.8, over_gable=0.5)
    ridge = gable_roof(bm, tags, **mroof, ridge_cap=d)
    gable_wall(bm, tags, mroof["cx"], cy, x0 - mroof["cx"], D, eave, ridge, "x", swatch="timber")
    gable_wall(bm, tags, mroof["cx"], cy, split - mroof["cx"], D, eave, ridge, "x", swatch="timber")
    # Wing: lower, roof along Y with its gable to the terrace.
    weave = 4.4
    box(bm, tags, (split, y0, 0.0), (x1, y1, 3.0), "stone")
    box(bm, tags, (split, y0, 3.0), (x1, y1, weave), "timber")
    wroof = dict(cx=(split + x1) / 2, cy=cy, length=D, span=x1 - split, eave_z=weave, along="y", pitch=28.0,
                 over_side=0.6, over_gable=0.6)
    wridge = gable_roof(bm, tags, **wroof, ridge_cap=d)
    for a in (y0 - cy, y1 - cy):
        gable_wall(bm, tags, wroof["cx"], cy, a, x1 - split, weave, wridge, "y", swatch="timber")
    # Bell tower on the main ridge, with a pyramid roof and a bell.
    tx, tw = -5.0, 0.9
    box(bm, tags, (tx - tw, cy - tw, ridge - 0.5), (tx + tw, cy + tw, ridge + 2.6), "timber")
    if d:
        for side, pos in (("front", cy - tw), ("back", cy + tw)):
            wall_slab(bm, tags, side, pos, tx, 0.45, ridge + 1.0, ridge + 2.3, 0.0, 0.03, "rubber")
        v.cone(bm, tags, tx, cy, ridge + 1.15, 0.38, 0.9, 8, "brass")
    v.cone(bm, tags, tx, cy, ridge + 2.6, tw * 1.5, 2.2, 4, ROOF, rot=math.pi / 4)
    v.cone(cap, cap_tags, tx, cy, ridge + 2.65, tw * 1.55, 2.0, 4, SNOW, rot=math.pi / 4)
    v.chimney(bm, tags, -11.0, cy + 3.0, eave + (D / 2 - 3.0) * math.tan(math.radians(28.0)) - 0.4, ridge + 1.2, detail=d)
    # Front: entrance, windows, a long upper balcony over the terrace.
    door(bm, tags, "front", y0, -4.0, 0.0, w=2.0, h=2.5, canopy=False, detail=d)
    for x in (-12.0, -9.5, -7.0, -1.5, 1.5):
        window(bm, tags, "front", y0, x, 1.8, 1.4, 1.4, shutters=d, detail=d)
    for x in (-12.0, -9.5, -7.0, -4.0, -1.5, 1.5):
        window(bm, tags, "front", y0, x, 5.0, 1.2, 1.3, shutters=d, detail=d)
    v.balcony(bm, tags, "front", y0, (x0 + split) / 2, (split - x0) / 2 - 0.4, 3.5, depth=1.2, detail=d)
    for x in (6.8, 10.9):
        window(bm, tags, "front", y0, x, 1.8, 1.6, 1.5, shutters=False, detail=d)
    window(bm, tags, "front", y0 - 0.1, (split + x1) / 2, 5.4, 1.0, 1.0, shutters=False, detail=d)
    for side, pos in (("left", x0), ("right", x1)):
        for y in (cy - 3.5, cy + 3.5):
            window(bm, tags, side, pos, y, 1.8, 1.2, 1.3, shutters=d, detail=d)
            if side == "left":
                window(bm, tags, side, pos, y, 5.0, 1.2, 1.3, shutters=d, detail=d)
    for x in (-10.0, -5.0, 0.0, 8.0):
        window(bm, tags, "back", y1, x, 1.8, 1.2, 1.3, shutters=False, detail=d)
    wall_slab(bm, tags, "front", y0, -4.0, 2.2, 2.75, 3.25, 0.0, 0.08, "timber-dark")
    if d:
        wall_slab(bm, tags, "front", y0, -4.0, 2.0, 2.85, 3.15, 0.08, 0.1, "brass")
    # Terrace 28 x 12: rows of tables with benches, parasols, deck chairs along the front rail.
    terrace_railing(bm, tags, f, d)
    for i, x in enumerate((-10.0, -4.5, 1.0, 6.5, 11.5)):
        for j, y in enumerate((-4.4, -7.8)):
            v.table_set(bm, tags, x, y, 3.0, d)
            if (i + j) % 2 == 0:
                v.parasol(bm, tags, x, y, 2.0, d)
    for x in (-12.0, -10.4, -8.8, -7.2, -5.6, 5.6, 7.2, 8.8, 10.4, 12.0):
        v.deck_chair(bm, tags, x, -11.9, d)
    v.roof_cap(cap, cap_tags, lod, mroof)
    v.roof_cap(cap, cap_tags, lod, wroof)
    return bm, tags, cap, cap_tags


def apres_ski_dancing(lod):
    """Timber hut with a big open bar front onto a wide terrace: long tables with benches, an outdoor DJ booth with
    speakers and a light truss, string lights on posts."""
    d = lod == 0
    f = FRAMES[DANCING]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 4.2
    v.substructure(bm, tags, f, d)
    log_walls(bm, tags, x0, y0, x1, y1, 0.0, eave, d)
    roof = dict(cx=0.0, cy=cy, length=D, span=W, eave_z=eave, along="y", pitch=35.0, over_side=0.5, over_gable=0.4)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (y0 - cy, y1 - cy):
        gable_wall(bm, tags, 0.0, cy, a, W, eave, ridge, "y", swatch="timber")
    # Open bar front: dark interior, lit back shelf, counter, awning on posts.
    wall_slab(bm, tags, "front", y0, 0.0, 5.6, 0.0, 3.1, 0.0, 0.05, "rubber")
    wall_slab(bm, tags, "front", y0, 0.0, 5.2, 1.9, 2.05, 0.05, 0.07, "lit-warm")
    wall_slab(bm, tags, "front", y0, 0.0, 5.2, 2.5, 2.65, 0.05, 0.07, "lit-warm")
    wall_slab(bm, tags, "front", y0, 0.0, 5.6, 0.0, 1.1, 0.05, 0.65, "timber-dark", top="timber-light")
    if d:
        wall_slab(bm, tags, "front", y0, 0.0, 5.6, 0.85, 0.95, 0.65, 0.68, "lit-magenta")
        for x in (-4.0, -2.0, 0.0, 2.0, 4.0):  # bar stools
            box(bm, tags, (x - 0.2, y0 - 1.25, 0.0), (x + 0.2, y0 - 0.85, 0.75), "rubber")
    box(bm, tags, (x0 - 0.1, y0 - 2.4, 3.2), (x1 + 0.1, y0, 3.45), "timber-dark", top=ROOF)
    for x in (x0 + 0.1, x1 - 0.1):
        box(bm, tags, (x - 0.1, y0 - 2.3, 0.0), (x + 0.1, y0 - 2.1, 3.2), "timber-dark")
    box(cap, cap_tags, (x0 - 0.2, y0 - 2.5, 3.45), (x1 + 0.2, y0, 3.8), SNOW)
    # Sign on the front gable.
    wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 3.2, 4.6, 6.0, 0.0, 0.1, "signal-red")
    for i in range(5 if d else 1):
        x = -2.4 + i * 1.2 if d else 0.0
        wall_slab(bm, tags, "front", y0 - 0.1, x, 0.45 if d else 2.8, 4.85, 5.75, 0.1, 0.13, "lit-warm")
    for side, pos in (("left", x0), ("right", x1)):
        for y in (cy - 2.5, cy + 2.5):
            window(bm, tags, side, pos, y, 1.8, 1.0, 1.0, shutters=False, detail=d)
    door(bm, tags, "back", y1, -4.0, 0.0, canopy=False, detail=d)
    # Terrace: long tables with benches in two blocks.
    terrace_railing(bm, tags, f, d)
    for x in (-8.0, -1.5):
        for y in (-3.0, -6.2, -9.4):
            v.table_set(bm, tags, x, y, 5.6, d)
    # DJ booth on the right: stage, desk with a lit front, stacked speakers, a light truss.
    sx, sy = 8.0, -7.5
    v.anchor("DJ", (sx, sy + 0.35, 0.4))  # party anchors (design 6): DJ behind the booth, spots on the truss
    for i in range(6):
        v.anchor(f"Lamp_{i}", (sx - 1.75 + i * 0.7, sy + 1.32, 3.35))
    v.area(0, sx - 2.6, sy - 5.2, sx + 2.6, sy - 2.3)
    box(bm, tags, (sx - 2.6, sy - 2.0, 0.0), (sx + 2.6, sy + 2.0, 0.4), "rubber")
    box(bm, tags, (sx - 1.3, sy - 0.9, 0.4), (sx + 1.3, sy - 0.1, 1.4), "timber-dark", top="steel")
    box(bm, tags, (sx - 1.3, sy - 0.94, 0.6), (sx + 1.3, sy - 0.9, 1.2), "lit-magenta")
    for s in (-1, 1):
        x = sx + s * 2.0
        box(bm, tags, (x - 0.45, sy - 1.2, 0.4), (x + 0.45, sy - 0.4, 1.6), "rubber")
        box(bm, tags, (x - 0.4, sy - 1.1, 1.6), (x + 0.4, sy - 0.45, 2.5), "rubber")
        if d:
            for z, r in ((0.95, 0.3), (2.05, 0.2)):
                v.plate(bm, tags, (x, sy - 1.2, z), v.ellipse(r, r, 8), (1, 0, 0), (0, 0, 1), (0, -0.03, 0), "slate")
        box(bm, tags, (x - 0.08, sy + 1.5, 0.4), (x + 0.08, sy + 1.66, 4.0), "galvanised")
    box(bm, tags, (sx - 2.1, sy + 1.45, 3.8), (sx + 2.1, sy + 1.7, 4.1), "galvanised")
    for i in range(6 if d else 2):
        x = sx - 1.75 + i * 0.7 if d else sx - 1.0 + i * 2.0
        box(bm, tags, (x - 0.15, sy + 1.2, 3.5), (x + 0.15, sy + 1.45, 3.8), "lit-cyan" if i % 2 else "lit-magenta")
    # String lights: posts at the terrace corners, strings round the terrace and up to the gable.
    xr, yf, yb = f.tw / 2 - 0.35, f.ty0 + 0.35, f.ty1 - 0.4
    posts = [(-xr, yf), (xr, yf), (-xr, yb), (xr, yb)]
    for x, y in posts:
        v.light_post(bm, tags, x, y, 4.5, d)
    cols = ("lit-warm", "lit-warm", "lit-magenta", "lit-warm", "lit-cyan")
    v.string_lights(bm, tags, (-xr, yf, 4.45), (xr, yf, 4.45), 1.0, d, colours=cols)
    v.string_lights(bm, tags, (-xr, yf, 4.45), (-xr, yb, 4.45), 0.8, d, colours=cols)
    v.string_lights(bm, tags, (xr, yf, 4.45), (xr, yb, 4.45), 0.8, d, colours=cols)
    apex = (0.0, y0 - 0.5, ridge - 0.8)
    for x in (-xr, xr):
        v.string_lights(bm, tags, (x, yf, 4.45), apex, 1.2, d, colours=cols)
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


DESIGNS = [
    v.Design(HUT, FRAMES[HUT], BUDGET, alpine_hut, 2),
    v.Design(PANORAMA, FRAMES[PANORAMA], BUDGET, panorama, 2),
    v.Design(LODGE, FRAMES[LODGE], BUDGET, mountain_lodge, 2),
    v.Design(DANCING, FRAMES[DANCING], BUDGET, apres_ski_dancing, 2),
]
