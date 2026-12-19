"""The seven valley venues (assets-restaurants-and-bars design §4, task 3.2): Schnitzel paradise, Regular restaurant,
Village pub, Lounge bar, Apres-ski bar, Disco and Nightclub. No terrace; the plinth is generated in Unity (task 4.2).

Imported by build_food_and_drink.py, which builds, reports, renders and exports. Each maker returns
(body bmesh, tags, Heavy cap bmesh, cap tags) for LOD 0 (detailed) or 1 (simplified).
"""
import math

import bmesh

import venue_kit as v
from venue_kit import ROOF, SNOW, Frame, box, door, gable_roof, gable_wall, wall_slab, window

SCHNITZEL, REGULAR, PUB = "Venue_SchnitzelParadise", "Venue_RegularRestaurant", "Venue_VillagePub"
LOUNGE, APRES_BAR, DISCO, NIGHTCLUB = "Venue_LoungeBar", "Venue_ApresSkiBar", "Venue_Disco", "Venue_Nightclub"

FRAMES = {SCHNITZEL: Frame(20, 14), REGULAR: Frame(16, 12), PUB: Frame(10, 8), LOUNGE: Frame(12, 10),
          APRES_BAR: Frame(14, 10), DISCO: Frame(18, 14), NIGHTCLUB: Frame(24, 18)}
FRAMES[LOUNGE].y0 += 1.2  # set back 1.2 m for the bar props in front, inside the footprint (design 3)
BUDGETS = {SCHNITZEL: 20000, REGULAR: 20000, PUB: 12000, LOUNGE: 12000, APRES_BAR: 12000, DISCO: 20000, NIGHTCLUB: 20000}


def roof_z(roof, s):
    """Top of a gable roof at distance s from the ridge line."""
    t = math.tan(math.radians(roof.get("pitch", 25.0)))
    return roof["eave_z"] + (roof["span"] / 2 - abs(s)) * t + 0.22


def schnitzel_paradise(lod):
    """Broad two-storey timber chalet on a stone base, big front gable, schnitzel-on-a-plate sign on the ridge."""
    d = lod == 0
    f = FRAMES[SCHNITZEL]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -5.6, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 6.2
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.0), (x1 + 0.05, y1 + 0.05, 1.2), "stone", top="rock-dark")
    box(bm, tags, (x0, y0, 1.2), (x1, y1, 3.4), "plaster")
    box(bm, tags, (x0, y0, 3.4), (x1, y1, eave), "timber")
    if d:
        box(bm, tags, (x0 - 0.06, y0 - 0.06, 3.3), (x1 + 0.06, y1 + 0.06, 3.45), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=D, span=W, eave_z=eave, along="y", pitch=28.0, over_side=0.6, over_gable=0.8)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (y0 - cy, y1 - cy):
        gable_wall(bm, tags, 0.0, cy, a, W, eave, ridge, "y", swatch="timber")
    # Front: double door, two rows of windows, a long balcony, two gable windows.
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.8, h=2.4, canopy=d, detail=d)
    for x in (-8.0, -5.4, -2.8, 2.8, 5.4, 8.0):
        window(bm, tags, "front", y0, x, 2.3, 1.4, 1.4, shutters=d, detail=d)
        window(bm, tags, "front", y0, x, 4.8, 1.2, 1.3, shutters=d, detail=d)
    v.balcony(bm, tags, "front", y0, 0.0, 9.2, 3.45, depth=1.0, detail=d)
    for x in (-1.6, 1.6):
        window(bm, tags, "front", y0 - 0.1, x, 7.6, 1.0, 1.2, shutters=False, detail=d)
    for side, pos in (("left", x0), ("right", x1)):
        for y in (-2.8, 1.0, 4.6):
            window(bm, tags, side, pos, y, 2.3, 1.4, 1.4, shutters=d, detail=d)
            window(bm, tags, side, pos, y, 4.8, 1.2, 1.3, shutters=d, detail=d)
    for x in (-6.0, -2.0, 2.0, 6.0):
        window(bm, tags, "back", y1, x, 4.8, 1.2, 1.3, shutters=False, detail=d)
    v.chimney(bm, tags, 5.0, 4.0, roof_z(roof, 5.0) - 0.6, ridge + 1.2, detail=d)
    # The sign: a red board on two posts straddling the ridge, tilted back 15 degrees towards the camera, with a
    # white plate, a golden schnitzel and a lemon wedge, lit edge on LOD0.
    tilt = math.radians(15)
    u, vv = (1, 0, 0), (0, math.sin(tilt), math.cos(tilt))
    n = (0, -math.cos(tilt), math.sin(tilt))
    sy = cy - 1.0
    c = (0.0, sy, ridge + 3.6)
    for x in (-1.9, 1.9):
        v.bar(bm, tags, (x, sy + 0.3, roof_z(roof, x) - 0.1), (x, sy + 0.9, ridge + 5.6), 0.22, "timber-dark")

    def front(offset):
        return (c[0] + n[0] * offset, c[1] + n[1] * offset, c[2] + n[2] * offset)

    def depth(t):
        return (n[0] * t, n[1] * t, n[2] * t)

    v.plate(bm, tags, c, [(-3.2, -2.5), (3.2, -2.5), (3.2, 2.5), (-3.2, 2.5)], u, vv, depth(0.2), "signal-red")
    segs = 20 if d else 10
    v.plate(bm, tags, front(0.2), v.ellipse(2.7, 2.2, segs), u, vv, depth(0.12), "snow")
    # Schnitzel: a lumpy oval, golden brown.
    lumps = [(2.0 + (0.18 if i % 3 == 0 else 0.0)) for i in range(segs)]
    outline = [(lumps[i] * math.cos(2 * math.pi * i / segs), 0.62 * lumps[i] * math.sin(2 * math.pi * i / segs) + 0.1)
               for i in range(segs)]
    v.plate(bm, tags, front(0.32), [(x - 0.3, y) for x, y in outline], u, vv, depth(0.1), "hay")
    v.plate(bm, tags, front(0.42), [(1.5, 0.9), (2.3, 0.9), (1.9, 1.6)], u, vv, depth(0.08), "lift-yellow")
    if d:
        for x, y in ((-1.2, 0.5), (0.2, 0.9), (0.9, -0.2), (-0.4, -0.5)):  # crumb flecks
            v.plate(bm, tags, front(0.42), v.ellipse(0.22, 0.14, 6, x, y), u, vv, depth(0.04), "timber-light")
        for a, b, w in (((-3.2, -2.5), (3.2, -2.5), 0.14), ((-3.2, 2.5), (3.2, 2.5), 0.14),
                        ((-3.2, -2.5), (-3.2, 2.5), 0.14), ((3.2, -2.5), (3.2, 2.5), 0.14)):
            p0 = tuple(front(0.2)[i] + a[0] * u[i] + a[1] * vv[i] for i in range(3))
            p1 = tuple(front(0.2)[i] + b[0] * u[i] + b[1] * vv[i] for i in range(3))
            v.bar(bm, tags, p0, p1, w, "lit-warm")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def regular_restaurant(lod):
    """Gasthof zur Post (game-play-food-drink-catalogue-expansion design §7): plastered one-storey inn with a timber
    upper gable and a gabled entrance porch, yellow shutters and a yellow post horn sign on the porch gable."""
    d = lod == 0
    f = FRAMES[REGULAR]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -4.4, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 3.8
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.0), (x1 + 0.05, y1 + 0.05, 0.6), "stone", top="rock-dark")
    box(bm, tags, (x0, y0, 0.6), (x1, y1, eave), "plaster")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=32.0, over_side=0.6, over_gable=0.6)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    if d:
        for a, side in ((x0, "left"), (x1, "right")):
            wall_slab(bm, tags, side, a, cy, D / 2, eave - 0.15, eave + 0.05, 0.1, 0.16, "timber-dark")
    # Porch: stone floor, two posts, its own timber gable roof.
    py0 = -5.75
    box(bm, tags, (-2.2, py0, 0.0), (2.2, y0, 0.18), "stone")
    for x in (-1.9, 1.9):
        box(bm, tags, (x - 0.12, py0 + 0.1, 0.18), (x + 0.12, py0 + 0.34, 3.0), "timber-dark")
    proof = dict(cx=0.0, cy=(py0 + y0 + 0.8) / 2, length=y0 + 0.8 - py0 - 0.4, span=4.0, eave_z=3.0, along="y",
                 pitch=38.0, over_side=0.2, over_gable=0.2)
    pridge = gable_roof(bm, tags, **proof, ridge_cap=d)
    gable_wall(bm, tags, 0.0, proof["cy"], py0 + 0.2 - proof["cy"], 4.0, 3.0, pridge, "y", swatch="timber")
    wall_slab(bm, tags, "front", py0 + 0.1, 0.0, 1.0, 3.3, 3.9, 0.0, 0.06, "timber-dark")
    if d:
        wall_slab(bm, tags, "front", py0 + 0.1, 0.0, 0.85, 3.42, 3.78, 0.06, 0.08, "hay")
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.8, h=2.3, canopy=False, detail=d)

    def shutters(side, pos, a, z, w, h):  # the Post's yellow shutters, on both levels of detail
        for s in (-1, 1):
            wall_slab(bm, tags, side, pos, a + s * (w / 2 + 0.08 + w / 4), w / 4, z - h / 2, z + h / 2, 0.02, 0.07, "lemon")

    for x in (-6.0, -3.6, 3.6, 6.0):
        window(bm, tags, "front", y0, x, 2.1, 1.4, 1.6, shutters=False, detail=d)
        shutters("front", y0, x, 2.1, 1.4, 1.6)
        if d:  # flower boxes
            wall_slab(bm, tags, "front", y0, x, 0.85, 1.0, 1.2, 0.0, 0.3, "timber-dark", top="signal-red")
    for side, pos in (("left", x0), ("right", x1)):
        for y in (-1.6, 2.6):
            window(bm, tags, side, pos, y, 2.1, 1.4, 1.6, shutters=False, detail=d)
            shutters(side, pos, y, 2.1, 1.4, 1.6)
        window(bm, tags, side, pos, cy, 5.0, 0.9, 1.0, shutters=False, detail=d)
    # Name band over the windows (yellow with dark letters) and the post horn on a yellow board on the porch gable.
    for x in (-4.8, 4.8):
        wall_slab(bm, tags, "front", y0, x, 2.0, 3.15, 3.6, 0.0, 0.06, "lemon")
        if d:
            for i in range(5):
                wall_slab(bm, tags, "front", y0, x - 1.6 + i * 0.8, 0.22, 3.25, 3.5, 0.06, 0.08, "rubber")
    v.disc(bm, tags, (0.0, py0 + 0.1, 4.2), 0.7, 16 if d else 8, 0.08, "lemon")
    v.posthorn(bm, tags, (-0.1, py0 - 0.04, 4.2), 0.8, d, swatch="rubber")
    for x in (-4.0, 0.0):
        window(bm, tags, "back", y1, x, 2.1, 1.4, 1.2, shutters=False, detail=d)
    door(bm, tags, "back", y1, 4.0, 0.0, canopy=False, detail=d)
    v.chimney(bm, tags, -4.0, 3.2, roof_z({**roof, "span": D}, 3.2 - cy) - 0.6, ridge + 1.0, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    v.roof_cap(cap, cap_tags, lod, proof)
    return bm, tags, cap, cap_tags


def village_pub(lod):
    """Narrow two-storey house: stone ground floor, plaster upper floor, steep roof, hanging sign and a porch."""
    d = lod == 0
    f = FRAMES[PUB]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -2.9, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 5.8
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 3.0), "stone")
    box(bm, tags, (x0, y0, 3.0), (x1, y1, eave), "plaster")
    if d:
        box(bm, tags, (x0 - 0.06, y0 - 0.06, 2.9), (x1 + 0.06, y1 + 0.06, 3.05), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=42.0, over_side=0.5, over_gable=0.3)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="plaster")
    door(bm, tags, "front", y0, -2.0, 0.0, w=1.1, h=2.2, canopy=True, detail=d)
    for x in (0.6, 2.8):
        window(bm, tags, "front", y0, x, 1.7, 1.0, 1.1, shutters=False, detail=d)
    for x in (-3.0, -1.0, 1.0, 3.0):
        window(bm, tags, "front", y0, x, 4.5, 0.9, 1.1, shutters=True, detail=d)
    for side, pos in (("left", x0), ("right", x1)):
        window(bm, tags, side, pos, cy, 4.5, 0.9, 1.1, shutters=True, detail=d)
        window(bm, tags, side, pos, cy, 7.0, 0.7, 0.8, shutters=False, detail=d)
    for x in (-2.0, 2.0):
        window(bm, tags, "back", y1, x, 4.5, 0.9, 1.1, shutters=True, detail=d)
    # Name board over the windows and a hanging sign on an iron arm at the right corner.
    wall_slab(bm, tags, "front", y0, 1.7, 1.9, 2.55, 3.0 if not d else 2.95, 0.0, 0.06, "timber-dark")
    if d:
        wall_slab(bm, tags, "front", y0, 1.7, 1.7, 2.63, 2.87, 0.06, 0.08, "brass")
    box(bm, tags, (4.05, y0 - 1.0, 3.55), (4.15, y0, 3.65), "rubber")
    box(bm, tags, (4.06, y0 - 0.95, 2.45), (4.14, y0 - 0.15, 3.45), "timber-dark")
    box(bm, tags, (4.02, y0 - 0.88, 2.55), (4.18, y0 - 0.22, 3.35), "hay")
    if d:  # a beer mug on the sign and a barrel by the door
        for s in (-1, 1):
            box(bm, tags, (4.0 if s < 0 else 4.17, y0 - 0.7, 2.7), (4.03 if s < 0 else 4.2, y0 - 0.42, 3.15), "snow")
        v.cylinder(bm, tags, -3.6, y0 - 0.5, 0.0, 1.0, 0.36, 8, "timber-dark", top="timber")
    v.chimney(bm, tags, 3.0, cy + 1.5, roof_z({**roof, "pitch": 42.0}, 1.5) - 0.8, ridge + 0.9, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def lounge_bar(lod):
    """Low dark-timber block behind a flat-roofed glass front section with warm light and a lit sign."""
    d = lod == 0
    f = FRAMES[LOUNGE]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    split = 0.2
    box(bm, tags, (x0, split, 0.0), (x1, y1, 4.4), "timber-dark")
    roof = dict(cx=0.0, cy=(split + y1) / 2, length=x1 - x0, span=y1 - split, eave_z=4.4, along="x", pitch=12.0,
                over_side=0.3, over_gable=0.3)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=False)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, roof["cy"], a, y1 - split, 4.4, ridge, "x", swatch="timber-dark")
    # Glass front: stone floor, warm-lit glazing, slim frames, flat roof with a lit fascia strip.
    box(bm, tags, (x0, y0, 0.0), (x1, split, 0.2), "stone")
    box(bm, tags, (x0 + 0.1, y0 + 0.1, 0.2), (x1 - 0.1, split, 3.0), "glass")
    v.flat_roof(bm, tags, cap, cap_tags, x0, y0, x1, split + 0.3, 3.0, swatch="timber-dark")
    box(bm, tags, (x0 - 0.02, y0 - 0.02, 2.88), (x1 + 0.02, y0 + 0.08, 3.0), "lit-warm")
    if d:
        for side in ((x0 - 0.02, x0 + 0.08), (x1 - 0.08, x1 + 0.02)):
            box(bm, tags, (side[0], y0, 2.88), (side[1], split, 3.0), "lit-warm")
        n = 6
        for i in range(n + 1):
            x = x0 + 0.05 + i * (x1 - x0 - 0.1) / n
            box(bm, tags, (x - 0.06, y0 + 0.02, 0.2), (x + 0.06, y0 + 0.14, 2.9), "rubber")
        for y in (y0 + 1.6, y0 + 3.2):
            for x in (x0 + 0.02, x1 - 0.14):
                box(bm, tags, (x, y - 0.06, 0.2), (x + 0.12, y + 0.06, 2.9), "rubber")
        box(bm, tags, (x0 + 0.02, y0 + 0.02, 1.05), (x1 - 0.02, y0 + 0.12, 1.12), "rubber")
    else:
        for x in (x0 + 0.05, 0.0, x1 - 0.05):
            box(bm, tags, (x - 0.06, y0 + 0.02, 0.2), (x + 0.06, y0 + 0.14, 2.9), "rubber")
    wall_slab(bm, tags, "front", y0 + 0.02, 0.0, 0.7, 0.2, 2.6, 0.02, 0.05, "lit-warm")
    # Sign on the block above the flat roof: black board with warm lettering.
    wall_slab(bm, tags, "front", split, 0.0, 3.0, 3.45, 4.25, 0.0, 0.08, "rubber")
    if d:
        for i in range(6):
            x = -2.25 + i * 0.9
            wall_slab(bm, tags, "front", split, x, 0.3, 3.6, 4.1, 0.08, 0.1, "lit-warm")
    else:
        wall_slab(bm, tags, "front", split, 0.0, 2.5, 3.65, 4.05, 0.08, 0.1, "lit-warm")
    for x in (-3.0, 3.0):
        window(bm, tags, "back", y1, x, 2.0, 1.0, 0.8, shutters=False, detail=d)
    door(bm, tags, "back", y1, 0.0, 0.0, canopy=False, detail=d)
    if d:  # two potted pines at the corners of the glass front
        for x in (x0 + 0.5, x1 - 0.5):
            box(bm, tags, (x - 0.28, y0 - 0.26, 0.0), (x + 0.28, y0 + 0.1, 0.6), "concrete")
            v.cone(bm, tags, x, y0 - 0.02, 0.6, 0.28, 1.4, 6, "pine")
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def apres_ski_bar(lod):
    """Barn-like timber building with a tall front gable, a wide open door and string lights."""
    d = lod == 0
    f = FRAMES[APRES_BAR]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -4.1, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 4.0
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.0), (x1 + 0.05, y1 + 0.05, 0.5), "stone")
    box(bm, tags, (x0, y0, 0.5), (x1, y1, eave), "timber")
    roof = dict(cx=0.0, cy=cy, length=D, span=W, eave_z=eave, along="y", pitch=40.0, over_side=0.5, over_gable=0.5)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (y0 - cy, y1 - cy):
        gable_wall(bm, tags, 0.0, cy, a, W, eave, ridge, "y", swatch="timber")
    if d:
        for side, pos, a0, a1 in (("left", x0, y0, y1), ("right", x1, y0, y1), ("back", y1, x0, x1)):
            n = int((a1 - a0) / 1.2)
            for i in range(1, n):
                wall_slab(bm, tags, side, pos, a0 + i * (a1 - a0) / n, 0.05, 0.5, eave, 0.0, 0.04, "timber-dark")
    # Wide open front door: dark interior, a lit bar counter, barn door leaves slid aside, hay-loft door above.
    wall_slab(bm, tags, "front", y0, 0.0, 2.5, 0.0, 3.4, 0.0, 0.05, "timber-dark")
    wall_slab(bm, tags, "front", y0, 0.0, 2.3, 0.0, 3.2, 0.05, 0.07, "rubber")
    wall_slab(bm, tags, "front", y0, 0.0, 2.1, 1.0, 1.15, 0.07, 0.09, "lit-warm")
    wall_slab(bm, tags, "front", y0, 0.0, 2.1, 2.2, 2.3, 0.07, 0.09, "lit-warm")
    for s in (-1, 1):
        wall_slab(bm, tags, "front", y0, s * 4.2, 1.3, 0.0, 3.2, 0.05, 0.15, "timber-dark")
        if d:
            v.bar(bm, tags, (s * 4.2 - 1.15, y0 - 0.17, 0.15), (s * 4.2 + 1.15, y0 - 0.17, 3.05), 0.14, "timber", h=0.04)
            v.bar(bm, tags, (s * 4.2 + 1.15, y0 - 0.17, 0.15), (s * 4.2 - 1.15, y0 - 0.17, 3.05), 0.14, "timber", h=0.04)
    wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 0.8, 5.6, 7.0, 0.0, 0.08, "timber-dark")
    wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 2.6, 4.2, 5.0, 0.0, 0.1, "signal-red")
    if d:
        wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 2.4, 4.4, 4.8, 0.1, 0.12, "snow")
    for side, pos in (("left", x0), ("right", x1)):
        for y in (-1.5, 1.5):
            window(bm, tags, side, pos, y, 2.2, 0.9, 0.9, shutters=False, detail=d)
    door(bm, tags, "back", y1, 3.5, 0.5, canopy=False, detail=d)
    # Posts at the front corners and string lights to the gable top and along the eaves.
    py = -4.8
    for x in (-6.6, 6.6):
        v.light_post(bm, tags, x, py, 4.2, d)
    apex = (0.0, y0 - 0.3, ridge - 0.6)
    for x in (-6.6, 6.6):
        v.string_lights(bm, tags, (x, py, 4.15), apex, 0.5, d, colours=("lit-warm", "lit-warm", "parasol-red"))
        v.string_lights(bm, tags, (x, py, 4.15), (math.copysign(6.85, x), y1 - 0.3, eave - 0.1), 0.3, d)
    v.string_lights(bm, tags, (-6.6, py, 4.15), (6.6, py, 4.15), 0.8, d, colours=("lit-warm", "lit-cyan", "lit-magenta"))
    if d:  # barrel tables by the door
        for x in (-4.6, 4.6):
            v.cylinder(bm, tags, x, -4.5, 0.0, 1.05, 0.38, 8, "timber-dark", top="timber")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def disco(lod):
    """Dark-clad building with coloured light strips, a lit entrance canopy and a mirror ball over the sign."""
    d = lod == 0
    f = FRAMES[DISCO]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -5.5, f.y1
    W, D, cy, eave = x1 - x0, y1 - y0, (y0 + y1) / 2, 6.0
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 0.5), "slate")
    box(bm, tags, (x0, y0, 0.5), (x1, y1, eave), "rubber")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=10.0, over_side=0.4, over_gable=0.3)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=False)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="rubber")
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 5.0), (x1 + 0.05, y1 + 0.05, 5.3), "lit-magenta")
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.55), (x1 + 0.05, y1 + 0.05, 0.7), "lit-cyan")
    if d:
        for x in (-7.6, -5.0, 5.0, 7.6):
            wall_slab(bm, tags, "front", y0, x, 0.1, 0.7, 5.0, 0.0, 0.08, "lit-cyan" if abs(x) > 6 else "lit-magenta")
        for side, pos in (("left", x0), ("right", x1)):
            for y in (-2.0, 1.0, 4.0):
                wall_slab(bm, tags, side, pos, y, 0.1, 0.7, 5.0, 0.0, 0.08, "lit-magenta")
    # Entrance: glowing doorway, cantilevered canopy with a lit underside and edge.
    wall_slab(bm, tags, "front", y0, 0.0, 1.6, 0.0, 2.8, 0.0, 0.05, "galvanised")
    wall_slab(bm, tags, "front", y0, 0.0, 1.4, 0.0, 2.6, 0.05, 0.07, "lit-warm")
    if d:
        wall_slab(bm, tags, "front", y0, 0.0, 0.03, 0.0, 2.6, 0.07, 0.09, "galvanised")
    cy0 = -6.85
    box(bm, tags, (-3.2, cy0, 3.1), (3.2, y0, 3.5), "rubber", top=ROOF)
    box(bm, tags, (-3.0, cy0 + 0.1, 3.05), (3.0, y0, 3.1), "lit-warm")
    box(bm, tags, (-3.22, cy0 - 0.02, 3.15), (3.22, cy0 + 0.08, 3.35), "lit-magenta")
    # Sign board with alternating light bars, a mirror ball above it.
    wall_slab(bm, tags, "front", y0, 0.0, 3.0, 3.7, 4.8, 0.0, 0.1, "slate")
    for i in range(5 if d else 2):
        x = -2.2 + i * 1.1 if d else -1.2 + i * 2.4
        wall_slab(bm, tags, "front", y0, x, 0.4 if d else 1.0, 3.9, 4.6, 0.1, 0.13, "lit-magenta" if i % 2 else "lit-cyan")
    bz = ridge + 1.2
    v.cone(bm, tags, 0.0, cy, bz, 0.9, 0.9, 8 if d else 4, "galvanised")
    v.cone(bm, tags, 0.0, cy, bz, 0.9, -0.9, 8 if d else 4, "galvanised")
    box(bm, tags, (-0.05, cy - 0.05, ridge), (0.05, cy + 0.05, bz - 0.9), "steel")
    for side, pos in (("left", x0), ("right", x1)):
        door(bm, tags, side, pos, 4.5, 0.0, canopy=False, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    box(cap, cap_tags, (-3.1, cy0 + 0.05, 3.5), (3.1, y0, 3.85), SNOW)
    return bm, tags, cap, cap_tags


def nightclub(lod):
    """Large dark flat-roofed block with a lit marquee, a queue rail and searchlights on the roof."""
    d = lod == 0
    f = FRAMES[NIGHTCLUB]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -5.2, f.y1
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 4.0), "slate")
    box(bm, tags, (x0, y0, 4.0), (x1, y1, 8.0), "rubber")
    v.flat_roof(bm, tags, cap, cap_tags, x0, y0, x1, y1, 8.0, parapet=0.8, swatch="rubber")
    box(bm, tags, (x0 - 0.05, y0 - 0.05, 7.5), (x1 + 0.05, y1 + 0.05, 7.75), "lit-magenta")
    if d:
        box(bm, tags, (x0 - 0.05, y0 - 0.05, 3.9), (x1 + 0.05, y1 + 0.05, 4.05), "lit-cyan")
        for x in (-9.0, -6.0, 6.0, 9.0):
            wall_slab(bm, tags, "front", y0, x, 0.6, 4.6, 6.8, 0.0, 0.05, "cab-glass")
    # Marquee over the entrance: lit edge, bulb row, glowing doors, the name board above it.
    wall_slab(bm, tags, "front", y0, 0.0, 1.8, 0.0, 3.0, 0.0, 0.05, "brass")
    wall_slab(bm, tags, "front", y0, 0.0, 1.6, 0.0, 2.8, 0.05, 0.07, "lit-magenta")
    my0 = -7.4
    box(bm, tags, (-5.0, my0, 3.2), (5.0, y0, 4.4), "rubber", top=ROOF)
    box(bm, tags, (-5.02, my0 - 0.02, 3.3), (5.02, my0 + 0.08, 4.3), "lit-warm")
    box(bm, tags, (-4.8, my0 + 0.1, 3.15), (4.8, y0, 3.2), "lit-warm")
    if d:
        for i in range(17):
            x = -4.8 + i * 0.6
            box(bm, tags, (x - 0.08, my0 - 0.14, 3.42), (x + 0.08, my0 - 0.02, 3.58), "lit-warm")
            box(bm, tags, (x - 0.08, my0 - 0.14, 4.02), (x + 0.08, my0 - 0.02, 4.18), "lit-warm")
        for x in (-4.4, 4.4):
            box(bm, tags, (x - 0.1, my0 + 0.1, 0.0), (x + 0.1, my0 + 0.3, 3.2), "brass")
    wall_slab(bm, tags, "front", y0, 0.0, 4.6, 4.8, 6.9, 0.0, 0.1, "lit-magenta")
    wall_slab(bm, tags, "front", y0, 0.0, 4.4, 5.0, 6.7, 0.1, 0.12, "rubber")
    for i in range(7 if d else 1):
        x = -3.3 + i * 1.1 if d else 0.0
        wall_slab(bm, tags, "front", y0, x, 0.4 if d else 3.8, 5.3, 6.4, 0.12, 0.15, "lit-cyan")
    # Queue rail: brass posts with a red rope from the door out along the front.
    ry = -8.3
    posts = [(-1.8 - i * 1.4, ry) for i in range(7)] if d else [(-1.8, ry), (-10.2, ry)]
    for x, y in posts:
        box(bm, tags, (x - 0.06, y - 0.06, 0.0), (x + 0.06, y + 0.06, 1.0), "brass")
    for (xa, ya), (xb, yb) in zip(posts, posts[1:]):
        v.bar(bm, tags, (xa, ya, 0.85), (xb, yb, 0.85), 0.06, "signal-red")
    if d:
        v.bar(bm, tags, (-1.8, ry, 0.85), (-1.8, my0 + 0.2, 0.85), 0.06, "signal-red")
    # Roof searchlights: housings on the roof and their beams (emissive bars).
    for i, (x, y) in enumerate(((-8.0, -2.0), (8.0, -2.0), (-8.0, 5.0), (8.0, 5.0))):
        z = 8.25
        box(bm, tags, (x - 0.5, y - 0.5, z), (x + 0.5, y + 0.5, z + 0.5), "steel")
        lean = -1 if x < 0 else 1
        top = (x + lean * 2.0, y - 2.5, z + 9.0)
        v.bar(bm, tags, (x, y, z + 0.5), top, 0.35, "lit-cyan" if i % 2 else "lit-magenta")
    for side, pos in (("left", x0), ("right", x1)):
        door(bm, tags, side, pos, 6.0, 0.0, canopy=False, detail=d)
    box(cap, cap_tags, (-4.95, my0 + 0.05, 4.4), (4.95, y0, 4.75), SNOW)
    return bm, tags, cap, cap_tags


DESIGNS = [
    v.Design(SCHNITZEL, FRAMES[SCHNITZEL], BUDGETS[SCHNITZEL], schnitzel_paradise, 0),
    v.Design(REGULAR, FRAMES[REGULAR], BUDGETS[REGULAR], regular_restaurant, 0),
    v.Design(PUB, FRAMES[PUB], BUDGETS[PUB], village_pub, 0),
    v.Design(LOUNGE, FRAMES[LOUNGE], BUDGETS[LOUNGE], lounge_bar, 0),
    v.Design(APRES_BAR, FRAMES[APRES_BAR], BUDGETS[APRES_BAR], apres_ski_bar, 1),
    v.Design(DISCO, FRAMES[DISCO], BUDGETS[DISCO], disco, 1),
    v.Design(NIGHTCLUB, FRAMES[NIGHTCLUB], BUDGETS[NIGHTCLUB], nightclub, 1),
]
