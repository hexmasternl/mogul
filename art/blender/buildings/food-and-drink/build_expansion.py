"""The food and drink catalogue expansion (game-play-food-drink-catalogue-expansion design §1, §7, tasks 7.1, 7.2):
8 new valley restaurants, 5 new valley bars and the 2 slopeside party venues. The Gasthof zur Post is the reskinned
Regular restaurant in build_valley.py.

Valley designs have no terrace (the plinth is generated in Unity). The slopeside designs stand in the middle of a
wrap-around terrace ring (WrapFrame) on a timber beam frame; the poles are drawn in Unity. Each design has its
signature feature (design §7): a pizza oven chimney, a beer-barrel sign, a cheese sign, a burger sign, a grill smoke
stack, red lanterns, an edelweiss sign with a canopy, a striped awning, a tiny log hut, a wine-barrel front, a green
front with a harp sign, an ice dome and a microphone sign; the Party Alm has a DJ stage and the Snow Lounge a DJ booth
on the downhill (front) side of the terrace, an open dance area and light fittings.

Imported by build_food_and_drink.py. Each maker returns (body bmesh, tags, Heavy cap bmesh, cap tags) for LOD 0
(detailed) or 1 (simplified). Frame: X = width, front at -Y (Unity +Z after the export turn), Z up.
"""
import math

import bmesh

import venue_kit as v
from venue_kit import ROOF, SNOW, Frame, WrapFrame, box, door, gable_roof, gable_wall, wall_slab, window

PIZZERIA, BIERSTUBE, KAESESTUBE = "Venue_Pizzeria", "Venue_Bierstube", "Venue_Kaesestube"
BURGER, STEAKHOUSE, NOODLE = "Venue_BurgerShack", "Venue_SteakhouseGrill", "Venue_NoodleBar"
GOURMET, CREPERIE = "Venue_GourmetEdelweiss", "Venue_Creperie"
SCHNAPPS, VINOTHEK, IRISH, IGLOO, KARAOKE = ("Venue_SchnappsHuette", "Venue_Vinothek", "Venue_IrishPub",
                                             "Venue_IglooBar", "Venue_KaraokeBar")
PARTY_ALM, SNOW_LOUNGE = "Venue_PartyAlm", "Venue_SnowLounge"

FRAMES = {
    PIZZERIA: Frame(16, 12), BIERSTUBE: Frame(18, 12), KAESESTUBE: Frame(14, 10), BURGER: Frame(12, 10),
    STEAKHOUSE: Frame(18, 14), NOODLE: Frame(12, 10), GOURMET: Frame(16, 12), CREPERIE: Frame(10, 8),
    SCHNAPPS: Frame(6, 5), VINOTHEK: Frame(12, 8), IRISH: Frame(14, 10), IGLOO: Frame(12, 12), KARAOKE: Frame(12, 10),
    PARTY_ALM: WrapFrame(24, 16, 8), SNOW_LOUNGE: WrapFrame(20, 14, 6),
}
FRAMES[BURGER].y0 += 1.5  # set back 1.5 m for the front terrace inside the footprint (design 3)
# As the venue model tests: restaurants 20,000, bars 12,000; slopeside 36,000 (design §7).
BUDGETS = {PIZZERIA: 20000, BIERSTUBE: 20000, KAESESTUBE: 20000, BURGER: 20000, STEAKHOUSE: 20000, NOODLE: 20000,
           GOURMET: 20000, CREPERIE: 20000, SCHNAPPS: 12000, VINOTHEK: 12000, IRISH: 12000, IGLOO: 12000,
           KARAOKE: 12000, PARTY_ALM: 36000, SNOW_LOUNGE: 36000}

# Front-facing sign axes: u along X, v up, extruded towards the front (-Y).
U, UP = (1, 0, 0), (0, 0, 1)


def out(t):
    return (0, -t, 0)


def shell(bm, tags, f, y0, eave, wall, along="x", pitch=30.0, base=None, base_h=0.6, over_side=0.6, over_gable=0.5,
          gable=None, ridge_cap=True, x0=None, x1=None, y1=None):
    """Walls (optional stone base), a gable roof along X or Y with its gable walls; returns the roof dict and ridge."""
    x0 = f.x0 if x0 is None else x0
    x1 = f.x1 if x1 is None else x1
    y1 = f.y1 if y1 is None else y1
    W, D, cy = x1 - x0, y1 - y0, (y0 + y1) / 2
    cx = (x0 + x1) / 2
    if base:
        box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.0), (x1 + 0.05, y1 + 0.05, base_h), base)
        box(bm, tags, (x0, y0, base_h), (x1, y1, eave), wall)
    else:
        box(bm, tags, (x0, y0, 0.0), (x1, y1, eave), wall)
    if along == "x":
        roof = dict(cx=cx, cy=cy, length=W, span=D, eave_z=eave, along="x", pitch=pitch, over_side=over_side,
                    over_gable=over_gable)
    else:
        roof = dict(cx=cx, cy=cy, length=D, span=W, eave_z=eave, along="y", pitch=pitch, over_side=over_side,
                    over_gable=over_gable)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=ridge_cap)
    if along == "x":
        for a in (x0 - cx, x1 - cx):
            gable_wall(bm, tags, cx, cy, a, D, eave, ridge, "x", swatch=gable or wall)
    else:
        for a in (y0 - cy, y1 - cy):
            gable_wall(bm, tags, cx, cy, a, W, eave, ridge, "y", swatch=gable or wall)
    return roof, ridge


def roof_top(roof, s):
    """Top of a gable roof at distance s across the ridge line."""
    return roof["eave_z"] + (roof["span"] / 2 - abs(s)) * math.tan(math.radians(roof["pitch"])) + 0.22


def shutter_windows(bm, tags, side, pos, xs, z, w, h, detail, colour):
    for x in xs:
        window(bm, tags, side, pos, x, z, w, h, shutters=False, detail=detail)
        if detail:
            for s in (-1, 1):
                wall_slab(bm, tags, side, pos, x + s * (w / 2 + 0.08 + w / 4), w / 4, z - h / 2, z + h / 2, 0.02, 0.07,
                          colour)


def board(bm, tags, y, x, z, hw, hh, swatch, edge=None, detail=True):
    """A name board on the front wall at y, with an optional lit edge."""
    wall_slab(bm, tags, "front", y, x, hw, z - hh, z + hh, 0.0, 0.08, swatch)
    if detail and edge:
        wall_slab(bm, tags, "front", y, x, hw - 0.12, z - hh + 0.12, z + hh - 0.12, 0.08, 0.1, edge)


def letters(bm, tags, y, x, z, n, swatch, h=0.3, depth=(0.08, 0.1)):
    for i in range(n):
        wall_slab(bm, tags, "front", y, x - (n - 1) * 0.35 + i * 0.7, 0.2, z - h / 2, z + h / 2, depth[0], depth[1], swatch)


# --- restaurants -----------------------------------------------------------------------------------------------


def pizzeria(lod):
    """Pizzeria Bella Neve: warm sand plaster house with arched-look windows, a green-white-red awning band, a round
    stone pizza oven with its tall chimney at the front corner, and a round pizza sign on the front gable."""
    d = lod == 0
    f = FRAMES[PIZZERIA]
    bm, tags = bmesh.new(), {}
    y0 = -4.3
    roof, ridge = shell(bm, tags, f, y0, 4.2, "sand", along="y", pitch=24.0, base="stone", base_h=0.7)
    door(bm, tags, "front", y0, -1.5, 0.0, w=1.6, h=2.4, canopy=False, detail=d)
    for x in (-5.6, 2.2, 5.6):
        window(bm, tags, "front", y0, x, 2.0, 1.4, 1.8, shutters=False, detail=d)
        if d:  # round window heads
            v.disc(bm, tags, (x, y0, 2.9), 0.7, 8, 0.05, "glass", ry=0.35)
    # Italian awning band: green, white and red stripes sloping out over the windows.
    stripes = 9 if d else 3
    for i in range(stripes):
        xa = -7.5 + i * 15.0 / stripes
        colour = ("cabin-green", "snow", "signal-red")[i % 3]
        v.bar(bm, tags, (xa + 7.5 / stripes, y0, 3.5), (xa + 7.5 / stripes, y0 - 1.1, 2.95), 15.0 / stripes, colour, h=0.08)
    for side, pos in (("left", f.x0), ("right", f.x1)):
        for y in (-1.5, 2.5):
            window(bm, tags, side, pos, y, 2.0, 1.2, 1.4, shutters=False, detail=d)
    # The pizza oven: a stone drum at the front right corner with a copper-capped chimney rising above the eaves.
    ox, oy = 5.8, f.y1 - 1.6
    v.cylinder(bm, tags, ox, oy, 0.0, 2.4, 1.0, 10 if d else 6, "stone", top="rock-dark")
    v.cylinder(bm, tags, ox, oy, roof_top(roof, ox) - 1.0, ridge + 2.6, 0.45, 8 if d else 4, "stone", top="rock-dark")
    box(bm, tags, (ox - 0.6, oy - 0.6, ridge + 2.6), (ox + 0.6, oy + 0.6, ridge + 2.8), "copper", top=ROOF)
    if d:  # the glowing oven mouth on the drum, facing the street
        wall_slab(bm, tags, "front", oy - 0.95, ox, 0.4, 0.8, 1.4, 0.0, 0.06, "rescue-orange")
    # Round pizza sign on the front gable: crust, tomato, cheese dots and basil leaves.
    c = (0.0, y0 - 0.15, roof["eave_z"] + 1.6)
    n = 18 if d else 8
    v.disc(bm, tags, c, 1.35, n, 0.1, "sand")
    v.disc(bm, tags, (c[0], c[1] - 0.1, c[2]), 1.1, n, 0.06, "signal-red")
    if d:
        for x, z in ((-0.5, 0.3), (0.4, 0.5), (0.1, -0.4), (-0.4, -0.5), (0.6, -0.1)):
            v.disc(bm, tags, (x, c[1] - 0.16, c[2] + z), 0.2, 6, 0.04, "lemon")
        for x, z in ((-0.1, 0.1), (0.5, 0.15), (-0.6, -0.1)):
            v.disc(bm, tags, (x, c[1] - 0.16, c[2] + z), 0.13, 5, 0.04, "pine-light")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def bierstube(lod):
    """Bierstube: long stone-and-timber house with dark beams and a big beer barrel hung over the door as its sign."""
    d = lod == 0
    f = FRAMES[BIERSTUBE]
    bm, tags = bmesh.new(), {}
    y0 = -4.2
    roof, ridge = shell(bm, tags, f, y0, 5.6, "timber", along="x", pitch=30.0, base="stone", base_h=2.8)
    if d:
        for x in (-8.0, -4.0, 0.0, 4.0, 8.0):
            wall_slab(bm, tags, "front", y0, x, 0.1, 2.8, 5.6, 0.0, 0.06, "timber-dark")
        box(bm, tags, (f.x0 - 0.06, y0 - 0.06, 2.75), (f.x1 + 0.06, f.y1 + 0.06, 2.9), "timber-dark")
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.8, h=2.4, canopy=True, detail=d)
    shutter_windows(bm, tags, "front", y0, (-6.4, -3.6, 3.6, 6.4), 1.6, 1.2, 1.2, d, "cabin-green")
    shutter_windows(bm, tags, "front", y0, (-6.0, -2.0, 2.0, 6.0), 4.2, 1.0, 1.1, d, "cabin-green")
    for side, pos in (("left", f.x0), ("right", f.x1)):
        window(bm, tags, side, pos, -1.0, 1.6, 1.2, 1.2, shutters=False, detail=d)
        window(bm, tags, side, pos, 1.5, 4.2, 1.0, 1.0, shutters=False, detail=d)
    # The beer barrel sign on an iron bracket above the door: a lying barrel with brass hoops and a foam crown.
    by = y0 - 0.9
    box(bm, tags, (-0.06, y0 - 1.3, 3.55), (0.06, y0, 3.65), "rubber")
    v.lying_barrel(bm, tags, -1.1, 1.1, by, 3.0, 0.55, 10 if d else 6, "timber-light", hoops="brass", detail=d)
    if d:
        v.disc(bm, tags, (1.12, by, 3.0), 0.35, 8, 0.05, "lemon", facing=(1, 0, 0))
        v.disc(bm, tags, (-1.12, by, 3.0), 0.35, 8, 0.05, "lemon", facing=(-1, 0, 0))
    board(bm, tags, y0, -4.8, 3.3, 2.0, 0.35, "timber-dark", edge="hay", detail=d)
    board(bm, tags, y0, 4.8, 3.3, 2.0, 0.35, "timber-dark", edge="hay", detail=d)
    v.chimney(bm, tags, -5.0, 2.0, roof_top(roof, 2.0 - roof["cy"]) - 0.6, ridge + 1.0, detail=d)
    if d:  # barrels as stand-up tables by the door
        for x in (-2.4, 2.4):
            v.cylinder(bm, tags, x, y0 - 0.6, 0.0, 1.05, 0.38, 8, "timber-dark", top="timber")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def kaesestube(lod):
    """Käsestube: cosy timber chalet with a deep roof, flower boxes and a cheese-wedge sign with holes on the gable."""
    d = lod == 0
    f = FRAMES[KAESESTUBE]
    bm, tags = bmesh.new(), {}
    y0 = -3.9
    roof, ridge = shell(bm, tags, f, y0, 3.6, "timber", along="y", pitch=30.0, base="stone", base_h=0.8, over_side=0.9)
    door(bm, tags, "front", y0, 2.6, 0.0, w=1.2, h=2.2, canopy=True, detail=d)
    for x in (-4.0, -1.4):
        window(bm, tags, "front", y0, x, 1.9, 1.2, 1.2, shutters=d, detail=d)
        if d:
            wall_slab(bm, tags, "front", y0, x, 0.75, 1.05, 1.25, 0.0, 0.3, "timber-dark", top="signal-red")
    for side, pos in (("left", f.x0), ("right", f.x1)):
        for y in (-1.5, 1.8):
            window(bm, tags, side, pos, y, 1.9, 1.0, 1.1, shutters=d, detail=d)
    # Cheese wedge sign on the front gable: a yellow triangular prism with darker holes.
    z = roof["eave_z"] + 1.4
    yf = y0 - 0.12
    v.prism(bm, tags, [(-1.8, yf, z - 0.8), (1.8, yf, z - 0.8), (1.0, yf, z + 0.9)], (0, -0.35, 0), "lemon")
    if d:
        for x, dz, r in ((-0.6, -0.3, 0.2), (0.5, -0.4, 0.16), (0.8, 0.25, 0.14), (-0.1, 0.1, 0.12)):
            v.disc(bm, tags, (x, yf - 0.35, z + dz), r, 6, 0.03, "hay")
    v.chimney(bm, tags, 3.6, 2.0, roof_top(roof, 3.6) - 0.6, ridge + 0.9, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def burger_shack(lod):
    """Burger Shack: a red-and-white boxy diner with a chrome band, a flat roof and a giant burger on top."""
    d = lod == 0
    f = FRAMES[BURGER]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 1.0), "signal-red")
    box(bm, tags, (x0, y0, 1.0), (x1, y1, 3.6), "snow")
    box(bm, tags, (x0 - 0.04, y0 - 0.04, 0.95), (x1 + 0.04, y1 + 0.04, 1.1), "galvanised")
    v.flat_roof(bm, tags, cap, cap_tags, x0, y0, x1, y1, 3.6, parapet=0.4, swatch="signal-red")
    # Wide diner windows with chrome frames, a glass door.
    wall_slab(bm, tags, "front", y0, -2.4, 2.6, 1.2, 2.9, 0.0, 0.04, "window")
    wall_slab(bm, tags, "front", y0, 3.2, 1.4, 1.2, 2.9, 0.0, 0.04, "window")
    wall_slab(bm, tags, "front", y0, 0.9, 0.7, 0.0, 2.6, 0.0, 0.05, "glass")
    if d:
        for x in (-4.9, -2.4, 0.1, 1.8, 4.5):
            wall_slab(bm, tags, "front", y0, x, 0.05, 1.2, 2.9, 0.04, 0.08, "galvanised")
        for side, pos in (("left", x0), ("right", x1)):
            wall_slab(bm, tags, side, pos, 0.0, 2.6, 1.2, 2.9, 0.0, 0.04, "window")
    # Lit name strip and the giant burger on the roof: bun, cheese, lettuce, patty, bun dome with sesame seeds.
    wall_slab(bm, tags, "front", y0, 0.0, 5.0, 3.1, 3.5, 0.04, 0.12, "lit-warm")
    bx, by, z, n = 0.0, 0.0, 4.25, 12 if d else 6
    v.cylinder(bm, tags, bx, by, z, z + 0.5, 1.8, n, "hay", top="hay")
    v.cylinder(bm, tags, bx, by, z + 0.5, z + 0.75, 2.0, n, "timber-dark")
    v.cylinder(bm, tags, bx, by, z + 0.75, z + 0.85, 2.05, n, "lemon")
    v.cylinder(bm, tags, bx, by, z + 0.85, z + 0.95, 2.1, n, "lime")
    v.dome(bm, tags, bx, by, z + 0.95, 1.85, 1.85, 1.3, 4 if d else 2, n, "hay")
    if d:
        for a in range(6):
            ang = a * math.pi / 3
            box(bm, tags, (1.1 * math.cos(ang) - 0.08, 1.1 * math.sin(ang) - 0.05, z + 1.95),
                (1.1 * math.cos(ang) + 0.08, 1.1 * math.sin(ang) + 0.05, z + 2.05), "snow")
    for x in (-1.5, 1.5):
        box(bm, tags, (x - 0.1, -0.1, 3.85), (x + 0.1, 0.1, z), "galvanised")
    door(bm, tags, "back", y1, 3.0, 0.0, canopy=False, detail=d)
    return bm, tags, cap, cap_tags


def steakhouse(lod):
    """Steakhouse Grill: dark timber ranch house on a stone base, a red board with horns, and a big steel grill
    smoke stack with smoke puffs at the side."""
    d = lod == 0
    f = FRAMES[STEAKHOUSE]
    bm, tags = bmesh.new(), {}
    y0 = -5.4
    roof, ridge = shell(bm, tags, f, y0, 4.2, "timber-dark", along="x", pitch=22.0, base="stone", base_h=1.0,
                        over_side=1.2, x1=f.x1 - 2.4)
    door(bm, tags, "front", y0, -1.0, 0.0, w=1.8, h=2.4, canopy=False, detail=d)
    for x in (-6.2, -3.6, 1.8, 4.2):
        window(bm, tags, "front", y0, x, 2.2, 1.4, 1.4, shutters=False, detail=d)
    if d:  # porch posts under the deep eave
        for x in (-7.8, -4.8, 2.8, 5.8):
            box(bm, tags, (x - 0.12, y0 - 1.1, 0.0), (x + 0.12, y0 - 0.86, 4.0), "timber")
    # Red sign board with a pair of steer horns over the door.
    board(bm, tags, y0 - 1.2, -1.0, 4.5, 2.2, 0.5, "signal-red", edge="lit-warm", detail=d)
    for s in (-1, 1):
        v.bar(bm, tags, (-1.0 + s * 0.6, y0 - 1.35, 5.2), (-1.0 + s * 1.9, y0 - 1.35, 5.9), 0.18, "sand")
        if d:
            v.bar(bm, tags, (-1.0 + s * 1.9, y0 - 1.35, 5.9), (-1.0 + s * 2.2, y0 - 1.35, 6.4), 0.12, "sand")
    # Grill house at the right with its steel smoke stack and three grey puffs.
    gx0, gx1 = f.x1 - 2.4, f.x1
    box(bm, tags, (gx0, -2.0, 0.0), (gx1, 4.0, 3.0), "stone")
    box(bm, tags, (gx0 - 0.1, -2.1, 3.0), (gx1 + 0.05, 4.1, 3.25), "slate", top=ROOF)
    sx, sy = gx0 + 1.2, 1.0
    v.cylinder(bm, tags, sx, sy, 3.25, ridge + 3.5, 0.45, 8 if d else 4, "steel", top="rubber")
    for i, (dz, r) in enumerate(((0.7, 0.55), (1.6, 0.75), (2.7, 0.95)) if d else ((1.2, 0.7),)):
        v.sphere(bm, tags, (sx + 0.3 * i, sy, ridge + 3.5 + dz), r, "galvanised", subdivisions=1)
    if d:
        wall_slab(bm, tags, "front", -2.0, sx, 0.6, 0.6, 1.6, 0.0, 0.05, "rescue-orange")  # the glowing grill hatch
    for side, pos in (("left", f.x0),):
        for y in (-2.5, 1.5):
            window(bm, tags, side, pos, y, 2.2, 1.2, 1.2, shutters=False, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    box(cap, cap_tags, (gx0 - 0.05, -2.05, 3.25), (gx1, 4.05, 3.6), SNOW)
    return bm, tags, cap, cap_tags


def noodle_bar(lod):
    """Asia Noodle Bar: red-walled building with dark timber, a two-tier roof and red paper lanterns along the front."""
    d = lod == 0
    f = FRAMES[NOODLE]
    bm, tags = bmesh.new(), {}
    y0 = -3.5
    roof, ridge = shell(bm, tags, f, y0, 3.4, "signal-red", along="x", pitch=22.0, base="timber-dark", base_h=0.5,
                        over_side=1.0, over_gable=0.8)
    # Upper tier: a narrower raised block with its own roof.
    cy = (y0 + f.y1) / 2
    box(bm, tags, (-3.0, cy - 1.6, roof_top(roof, 1.6) - 0.6), (3.0, cy + 1.6, ridge + 1.6), "signal-red")
    roof2 = dict(cx=0.0, cy=cy, length=6.0, span=3.2, eave_z=ridge + 1.6, along="x", pitch=26.0, over_side=0.6,
                 over_gable=0.5)
    ridge2 = gable_roof(bm, tags, **roof2, ridge_cap=d)
    for a in (-3.0, 3.0):
        gable_wall(bm, tags, 0.0, cy, a, 3.2, roof2["eave_z"], ridge2, "x", swatch="timber-dark")
    if d:
        for x in (f.x0, -1.8, 1.8, f.x1):
            wall_slab(bm, tags, "front", y0, x if abs(x) < 5 else x - math.copysign(0.1, x), 0.1, 0.5, 3.4, 0.0, 0.08, "timber-dark")
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.4, h=2.3, canopy=False, detail=d)
    for x in (-3.6, 3.6):
        window(bm, tags, "front", y0, x, 1.8, 1.6, 1.2, shutters=False, detail=d)
    board(bm, tags, y0, 0.0, 2.95, 1.6, 0.3, "rubber", edge="lemon", detail=d)
    # Red lanterns hanging from the eave line: cylinders with a warm band and a dark cap.
    xs = (-5.0, -3.0, -1.0, 1.0, 3.0, 5.0) if d else (-4.0, 0.0, 4.0)
    ly = y0 - 0.9
    for x in xs:
        v.cylinder(bm, tags, x, ly, 2.2, 2.9, 0.3, 8 if d else 4, "signal-red", top="rubber")
        if d:
            v.cylinder(bm, tags, x, ly, 2.48, 2.62, 0.31, 8, "lit-warm")
            box(bm, tags, (x - 0.02, ly - 0.02, 2.9), (x + 0.02, ly + 0.02, 3.2), "rubber")
    v.bar(bm, tags, (xs[0] - 0.5, ly, 3.2), (xs[-1] + 0.5, ly, 3.2), 0.05, "rubber")
    for side, pos in (("left", f.x0), ("right", f.x1)):
        window(bm, tags, side, pos, 0.5, 1.8, 1.2, 1.0, shutters=False, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    v.roof_cap(cap, cap_tags, lod, roof2)
    return bm, tags, cap, cap_tags


def gourmet(lod):
    """Gourmet "Edelweiss": elegant white house with tall windows, a navy entrance canopy on brass posts and a round
    navy sign with a white edelweiss."""
    d = lod == 0
    f = FRAMES[GOURMET]
    bm, tags = bmesh.new(), {}
    y0 = -4.4
    roof, ridge = shell(bm, tags, f, y0, 5.0, "plaster", along="x", pitch=35.0, base="slate", base_h=0.5)
    if d:  # cornice
        box(bm, tags, (f.x0 - 0.1, y0 - 0.1, 4.8), (f.x1 + 0.1, f.y1 + 0.1, 5.0), "stone")
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.6, h=2.6, canopy=False, detail=d)
    for x in (-6.0, -3.8, 3.8, 6.0):
        window(bm, tags, "front", y0, x, 2.5, 1.2, 2.8, shutters=False, detail=d)
    for side, pos in (("left", f.x0), ("right", f.x1)):
        for y in (-2.0, 2.0):
            window(bm, tags, side, pos, y, 2.5, 1.2, 2.8, shutters=False, detail=d)
    # Navy canopy reaching out to the street on four brass posts.
    cy0 = -5.9
    box(bm, tags, (-1.6, cy0, 2.9), (1.6, y0, 3.1), "navy", top=ROOF)
    for x in (-1.5, 1.5):
        box(bm, tags, (x - 0.05, cy0 + 0.05, 0.0), (x + 0.05, cy0 + 0.15, 2.9), "brass")
    if d:
        box(bm, tags, (-1.62, cy0 - 0.02, 2.75), (1.62, cy0 + 0.04, 2.9), "navy")
        box(bm, tags, (-1.4, cy0 + 0.2, 2.86), (1.4, y0, 2.9), "lit-warm")
    # Round sign with the edelweiss: six white petals and a yellow centre.
    c = (0.0, y0 - 0.05, 4.1)
    v.disc(bm, tags, c, 0.7, 14 if d else 8, 0.08, "navy")
    for i in range(6 if d else 3):
        a = i * math.pi / (3 if d else 1.5)
        v.disc(bm, tags, (0.33 * math.cos(a), c[1] - 0.09, c[2] + 0.33 * math.sin(a)), 0.2, 5, 0.04, "snow", ry=0.11)
    v.disc(bm, tags, (0.0, c[1] - 0.12, c[2]), 0.12, 6, 0.04, "lemon")
    letters(bm, tags, y0, -4.9, 4.3, 4 if d else 1, "brass")
    letters(bm, tags, y0, 4.9, 4.3, 4 if d else 1, "brass")
    for x in (-5.0, 5.0):
        v.chimney(bm, tags, x, 2.4, roof_top(roof, 2.4 - roof["cy"]) - 0.6, ridge + 0.8, detail=d)
    if d:  # potted bay trees by the door
        for x in (-1.2, 1.2):
            box(bm, tags, (x - 0.25, y0 - 0.45, 0.0), (x + 0.25, y0 - 0.05, 0.55), "slate")
            v.sphere(bm, tags, (x, y0 - 0.25, 1.1), 0.45, "pine-light")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    box(cap, cap_tags, (-1.55, cy0 + 0.05, 3.1), (1.55, y0, 3.4), SNOW)
    return bm, tags, cap, cap_tags


def creperie(lod):
    """Crêperie & Café: small pink cottage with a pink-and-white striped awning, café tables and a crêpe sign."""
    d = lod == 0
    f = FRAMES[CREPERIE]
    bm, tags = bmesh.new(), {}
    y0 = -2.8
    roof, ridge = shell(bm, tags, f, y0, 3.2, "pink", along="x", pitch=38.0, base="stone", base_h=0.4,
                        gable="plaster")
    door(bm, tags, "front", y0, 2.4, 0.0, w=1.1, h=2.1, canopy=False, detail=d)
    window(bm, tags, "front", y0, -1.4, 1.6, 3.6, 1.4, shutters=False, detail=d)
    # Striped awning sloping out over the shop window and the door.
    n = 12 if d else 4
    for i in range(n):
        xa = -4.3 + (i + 0.5) * 8.6 / n
        v.bar(bm, tags, (xa, y0, 2.95), (xa, y0 - 1.0, 2.45), 8.6 / n, "pink" if i % 2 else "snow", h=0.07)
    if d:
        for i in range(n):  # scalloped valance
            xa = -4.3 + (i + 0.5) * 8.6 / n
            box(bm, tags, (xa - 0.3, y0 - 1.04, 2.2), (xa + 0.3, y0 - 0.98, 2.45), "pink" if i % 2 else "snow")
    for side, pos in (("left", f.x0), ("right", f.x1)):
        window(bm, tags, side, pos, 0.5, 1.6, 1.0, 1.1, shutters=d, detail=d)
        window(bm, tags, side, pos, 0.5, 4.0, 0.7, 0.7, shutters=False, detail=d)
    # Crêpe sign: a folded golden crêpe on a white plate, high on the front gable.
    v.disc(bm, tags, (0.0, f.y0 + 0.3, 3.95), 0.65, 12 if d else 6, 0.06, "snow")
    v.prism(bm, tags, [(-0.5, f.y0 + 0.24, 3.65), (0.55, f.y0 + 0.24, 3.75), (-0.1, f.y0 + 0.24, 4.3)], (0, -0.08, 0),
            "hay")
    if d:  # two round café tables under the awning
        for x in (-3.4, 0.6):
            v.cylinder(bm, tags, x, y0 - 0.6, 0.0, 0.75, 0.35, 8, "galvanised", top="snow")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


# --- bars ------------------------------------------------------------------------------------------------------


def schnapps_huette(lod):
    """Schnapps Hütte: a tiny log hut with a serving hatch, a shingle roof, a bottle sign and string lights."""
    d = lod == 0
    f = FRAMES[SCHNAPPS]
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = f.x0, f.x1, -1.5, f.y1  # the counter and the light posts stand in front
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 2.6), "timber")
    if d:
        for i in range(1, 7):
            z = i * 2.6 / 7
            box(bm, tags, (x0 - 0.05, y0 - 0.05, z - 0.03), (x1 + 0.05, y1 + 0.05, z + 0.03), "timber-dark")
        for x in (x0, x1):
            for y in (y0, y1):
                box(bm, tags, (x - 0.15, y - 0.15, 0.0), (x + 0.15, y + 0.15, 2.6), "timber-dark")
    roof = dict(cx=0.0, cy=(y0 + y1) / 2, length=y1 - y0, span=x1 - x0, eave_z=2.6, along="y", pitch=38.0,
                over_side=0.4, over_gable=0.25)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (y0 - roof["cy"], y1 - roof["cy"]):
        gable_wall(bm, tags, 0.0, roof["cy"], a, x1 - x0, 2.6, ridge, "y", swatch="timber")
    # Serving hatch: an open flap, a lit opening and a plank counter.
    wall_slab(bm, tags, "front", y0, 0.0, 1.3, 1.0, 1.9, 0.0, 0.04, "lit-warm")
    wall_slab(bm, tags, "front", y0, 0.0, 1.5, 0.92, 1.02, 0.0, 0.45, "timber-dark", top=ROOF)
    wall_slab(bm, tags, "front", y0, 0.0, 1.45, 2.0, 2.08, 0.0, 0.7, "timber-light", top=ROOF)
    # Bottle sign on the gable: dark green bottle with a lit label.
    z = 3.4
    v.prism(bm, tags, [(-0.18, y0 - 0.12, z - 0.55), (0.18, y0 - 0.12, z - 0.55), (0.18, y0 - 0.12, z + 0.2),
                       (0.08, y0 - 0.12, z + 0.35), (0.08, y0 - 0.12, z + 0.6), (-0.08, y0 - 0.12, z + 0.6),
                       (-0.08, y0 - 0.12, z + 0.35), (-0.18, y0 - 0.12, z + 0.2)], (0, -0.1, 0), "cabin-green")
    wall_slab(bm, tags, "front", y0 - 0.22, 0.0, 0.14, z - 0.3, z - 0.05, 0.0, 0.03, "lit-warm")
    if d:  # string lights from the gable to two posts and a barrel table
        for x in (-2.4, 2.4):
            v.light_post(bm, tags, x, y0 - 0.8, 2.6, d)
            v.string_lights(bm, tags, (x, y0 - 0.8, 2.55), (0.0, y0 - 0.1, ridge - 0.2), 0.25, d,
                            colours=("lit-warm", "parasol-red"), spacing=0.6)
        v.cylinder(bm, tags, 1.9, y1 - 0.3, 0.0, 0.9, 0.3, 8, "timber-dark", top="timber")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def vinothek(lod):
    """Wine Bar "Vinothek": a stone building whose front is a wall of wine-barrel ends, with a grape sign."""
    d = lod == 0
    f = FRAMES[VINOTHEK]
    bm, tags = bmesh.new(), {}
    y0 = -2.6
    roof, ridge = shell(bm, tags, f, y0, 4.5, "stone", along="x", pitch=28.0, gable="plaster")
    # Barrel front: rows of barrel ends (dark oak with brass rims) left and right of the door.
    n = 10 if d else 5
    rows = (0.55, 1.65, 2.75) if d else (1.1, 2.6)
    r = 0.52 if d else 0.7
    for z in rows:
        for x in ((-4.8, -3.7, -2.6, 2.6, 3.7, 4.8) if d else (-4.0, -2.6, 2.6, 4.0)):
            v.disc(bm, tags, (x, y0, z), r, n, 0.3, "timber-dark")
            if d:
                v.disc(bm, tags, (x, y0 - 0.3, z), r * 0.8, n, 0.03, "bark-red")
                box(bm, tags, (x - 0.06, y0 - 0.36, z - 0.06), (x + 0.06, y0 - 0.33, z + 0.06), "brass")
    door(bm, tags, "front", y0, 0.0, 0.0, w=1.4, h=2.4, canopy=False, detail=d)
    # Grape sign: a cluster of wine-red balls under a green leaf, over the door.
    gz = 3.35
    for i, (x, z) in enumerate(((-0.3, 0.3), (0.0, 0.3), (0.3, 0.3), (-0.15, 0.0), (0.15, 0.0), (0.0, -0.3))):
        if d or i % 2 == 0:
            v.sphere(bm, tags, (x, y0 - 0.3, gz + z), 0.17, "bark-red", subdivisions=1)
    v.disc(bm, tags, (0.0, y0 - 0.15, gz + 0.62), 0.35, 5, 0.06, "pine-light", ry=0.18)
    board(bm, tags, y0, -3.7, 3.65, 1.8, 0.25, "rubber", edge="brass", detail=d)
    board(bm, tags, y0, 3.7, 3.65, 1.8, 0.25, "rubber", edge="brass", detail=d)
    for side, pos in (("left", f.x0), ("right", f.x1)):
        window(bm, tags, side, pos, 1.0, 2.0, 1.0, 1.2, shutters=False, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def irish_pub(lod):
    """Irish Pub: a green painted shopfront with a gold-lettered fascia and a hanging harp sign, plaster above."""
    d = lod == 0
    f = FRAMES[IRISH]
    bm, tags = bmesh.new(), {}
    y0 = -3.6
    roof, ridge = shell(bm, tags, f, y0, 5.6, "plaster", along="x", pitch=32.0, base="cabin-green", base_h=3.0)
    # Shopfront: pilasters, two bay windows, a door, a fascia with brass letters.
    wall_slab(bm, tags, "front", y0, 0.0, 6.6, 0.0, 3.2, 0.0, 0.15, "cabin-green")
    wall_slab(bm, tags, "front", y0, 0.0, 6.4, 2.45, 3.05, 0.15, 0.3, "cabin-green")
    letters(bm, tags, y0 - 0.3, 0.0, 2.75, 8 if d else 1, "brass", h=0.32, depth=(0.0, 0.03))
    for x in (-3.6, 3.6):
        wall_slab(bm, tags, "front", y0 - 0.15, x, 1.9, 0.7, 2.2, 0.0, 0.06, "window")
        if d:
            for dx in (-1.0, 0.0, 1.0):
                wall_slab(bm, tags, "front", y0 - 0.15, x + dx, 0.04, 0.7, 2.2, 0.06, 0.09, "cabin-green")
    door(bm, tags, "front", y0 - 0.15, 0.0, 0.0, w=1.2, h=2.2, canopy=False, detail=d)
    if d:
        for x in (-6.5, -1.0, 1.0, 6.5):
            wall_slab(bm, tags, "front", y0 - 0.15, x, 0.15, 0.0, 2.45, 0.0, 0.12, "cabin-green")
    for x in (-4.0, 0.0, 4.0):
        window(bm, tags, "front", y0, x, 4.3, 1.0, 1.2, shutters=False, detail=d)
    for side, pos in (("left", f.x0), ("right", f.x1)):
        window(bm, tags, side, pos, 0.5, 4.3, 1.0, 1.2, shutters=False, detail=d)
    # Hanging harp sign on an iron arm at the left corner: a green board with a gold harp (frame and strings).
    ax = -6.2
    box(bm, tags, (ax - 0.05, y0 - 1.2, 3.75), (ax + 0.05, y0, 3.85), "rubber")
    box(bm, tags, (ax - 0.05, y0 - 1.1, 2.55), (ax + 0.05, y0 - 0.2, 3.65), "cabin-green")
    for s, xx in ((-1, ax - 0.08), (1, ax + 0.08)):
        hy = y0 - 0.65
        v.bar(bm, tags, (xx, hy - 0.3, 2.7), (xx, hy - 0.3, 3.5), 0.06, "brass")
        v.bar(bm, tags, (xx, hy - 0.3, 3.5), (xx, hy + 0.3, 3.3), 0.06, "brass")
        v.bar(bm, tags, (xx, hy + 0.3, 3.3), (xx, hy - 0.3, 2.7), 0.06, "brass")
        if d:
            for t in (0.25, 0.5, 0.75):
                v.bar(bm, tags, (xx, hy - 0.3 + 0.6 * t, 2.7 + 0.6 * t), (xx, hy - 0.3 + 0.6 * t, 3.5 - 0.2 * t), 0.02,
                      "brass")
    v.chimney(bm, tags, 4.5, 2.0, roof_top(roof, 2.0 - roof["cy"]) - 0.6, ridge + 1.0, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def igloo_bar(lod):
    """Igloo Bar: an ice dome of snow blocks with an entrance tunnel, cyan-glowing ice windows and a small timber
    porch roof (the only roof slot: the dome is snow and never changes with the snow level)."""
    d = lod == 0
    f = FRAMES[IGLOO]
    bm, tags = bmesh.new(), {}
    r = 5.6
    v.dome(bm, tags, 0.0, 0.6, 0.0, r, r - 0.4, 4.6, 7 if d else 3, 20 if d else 8, "snow", band="snow-shade" if d else None)
    # Entrance tunnel at the front: a half barrel of snow, lit inside, with a timber porch roof.
    ty0, ty1 = f.y0 + 0.1, -3.6
    n = 8 if d else 4
    pts = [(1.4 * math.cos(math.pi * i / n), 0.0, 1.9 * math.sin(math.pi * i / n)) for i in range(n + 1)]
    v.prism(bm, tags, [(x, ty0, z) for x, _, z in pts], (0, ty1 - ty0, 0), "snow")
    wall_slab(bm, tags, "front", ty0, 0.0, 0.8, 0.0, 1.6, 0.0, 0.04, "lit-cyan")
    box(bm, tags, (-1.3, ty0 - 0.05, 2.0), (1.3, ty0 + 1.2, 2.15), "timber-dark", top=ROOF)
    for x in (-1.2, 1.2):
        box(bm, tags, (x - 0.06, ty0, 0.0), (x + 0.06, ty0 + 0.12, 2.0), "timber-dark")
    # Ice windows glowing cyan around the dome, and an ice-block bar sign.
    for a in ((-50, 30, 70, 110, 150, 230) if d else (-50, 230)):
        ang = math.radians(a)
        cx, cy = (r - 0.6) * math.cos(ang), 0.6 + (r - 1.0) * math.sin(ang)
        v.disc(bm, tags, (cx, cy, 1.9), 0.55, 6, 0.5, "lit-cyan", facing=(math.cos(ang), math.sin(ang), 0.0))
    box(bm, tags, (-1.0, ty0 - 0.1, 2.25), (1.0, ty0 + 0.3, 2.85), "snow-shade")
    if d:
        letters(bm, tags, ty0 - 0.1, 0.0, 2.55, 4, "lit-cyan", h=0.3, depth=(0.0, 0.03))
        for x in (-3.0, 3.0):  # ice-block stools and tables by the entrance
            v.cylinder(bm, tags, x, -5.2, 0.0, 0.9, 0.4, 6, "snow-shade", top="snow")
    cap, cap_tags = bmesh.new(), {}
    box(cap, cap_tags, (-1.25, ty0, 2.15), (1.25, ty0 + 1.15, 2.4), SNOW)
    return bm, tags, cap, cap_tags


def karaoke_bar(lod):
    """Karaoke Bar: a dark building with neon strips, a lit stage window and a giant microphone sign on the roof."""
    d = lod == 0
    f = FRAMES[KARAOKE]
    bm, tags = bmesh.new(), {}
    y0 = -3.9
    roof, ridge = shell(bm, tags, f, y0, 4.6, "graphite", along="x", pitch=14.0, gable="graphite", ridge_cap=False)
    box(bm, tags, (f.x0 - 0.04, y0 - 0.04, 4.2), (f.x1 + 0.04, f.y1 + 0.04, 4.4), "lit-magenta")
    if d:
        box(bm, tags, (f.x0 - 0.04, y0 - 0.04, 0.3), (f.x1 + 0.04, f.y1 + 0.04, 0.42), "lit-cyan")
    # Stage window with a warm glow and a silhouette mic stand, glowing door, music notes.
    wall_slab(bm, tags, "front", y0, -2.6, 2.3, 0.8, 3.4, 0.0, 0.04, "lit-warm")
    if d:
        wall_slab(bm, tags, "front", y0, -2.6, 0.04, 0.8, 2.4, 0.04, 0.06, "rubber")
        for x in (-4.6, -0.6):
            wall_slab(bm, tags, "front", y0, x, 0.06, 0.8, 3.4, 0.04, 0.07, "lit-magenta")
    wall_slab(bm, tags, "front", y0, 3.0, 0.8, 0.0, 2.4, 0.0, 0.05, "lit-magenta")
    for x, z in ((1.0, 3.2), (4.6, 3.0)) if d else ((4.6, 3.0),):
        v.disc(bm, tags, (x, y0, z), 0.22, 6, 0.06, "lit-cyan", ry=0.16)
        wall_slab(bm, tags, "front", y0, x + 0.18, 0.04, z, z + 0.7, 0.0, 0.06, "lit-cyan")
    # The microphone: a black handle leaning back, a silver mesh head, a lit ring, on a short mast.
    base = (0.0, 0.0, ridge)
    head = (0.0, -0.6, ridge + 3.6)
    v.bar(bm, tags, base, (0.0, -0.35, ridge + 2.6), 0.5, "rubber")
    v.cylinder(bm, tags, 0.0, -0.4, ridge + 2.5, ridge + 2.75, 0.4, 8 if d else 4, "lit-magenta")
    v.sphere(bm, tags, head, 0.85, "galvanised", subdivisions=2 if d else 1)
    box(bm, tags, (-0.15, -0.15, roof_top(roof, 0.0) - 0.5), (0.15, 0.15, ridge + 0.1), "rubber")
    for side, pos in (("left", f.x0), ("right", f.x1)):
        door(bm, tags, side, pos, 2.0, 0.0, canopy=False, detail=d)
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


# --- slopeside -------------------------------------------------------------------------------------------------


def wrap_deck(bm, tags, f, detail, glass=False):
    """The beam frame under building and ring, the deck on the ring (z = 0), and a railing round the outside with an
    opening at the back for skiers coming in from the slope."""
    hw, hd = f.W / 2 - 0.05, f.F / 2 - 0.05
    bw, bd = f.bw / 2, f.bd / 2
    box(bm, tags, (-bw + 0.3, -bd + 0.3, -0.6), (bw - 0.3, bd - 0.3, 0.0), "timber-dark")
    for lo, hi in (((-hw, -hd), (hw, -bd)), ((-hw, bd), (hw, hd)), ((-hw, -bd), (-bw, bd)), ((bw, -bd), (hw, bd))):
        box(bm, tags, (lo[0], lo[1], -0.22), (hi[0], hi[1], 0.0), "deck-timber")
    for lo, hi in (((-hw, -hd), (hw, -hd + 0.3)), ((-hw, hd - 0.3), (hw, hd)), ((-hw, -hd), (-hw + 0.3, hd)),
                   ((hw - 0.3, -hd), (hw, hd))):
        box(bm, tags, (lo[0], lo[1], -0.6), (hi[0], hi[1], -0.22), "timber-dark")
    if detail:
        for x in (-hw / 2, 0.0, hw / 2):
            box(bm, tags, (x - 0.12, -hd, -0.55), (x + 0.12, hd, -0.22), "timber-dark")
    xr, yr = hw - 0.12, hd - 0.12
    gap = 2.5
    v.railing(bm, tags, [((-xr, -yr), (xr, -yr)), ((-xr, -yr), (-xr, yr)), ((xr, -yr), (xr, yr)),
                         ((-xr, yr), (-gap, yr)), ((gap, yr), (xr, yr))], detail, glass=glass)


def dance_floor(bm, tags, x0, y0, x1, y1, detail, colours=("lit-magenta", "lit-cyan", "lemon")):
    """An open dance area: lit tiles flush on the deck (one slab on the simple level)."""
    if not detail:
        box(bm, tags, (x0, y0, 0.0), (x1, y1, 0.03), colours[0])
        return
    nx, ny = max(2, int((x1 - x0) / 1.6)), max(2, int((y1 - y0) / 1.6))
    for i in range(nx):
        for j in range(ny):
            a0, a1 = x0 + i * (x1 - x0) / nx, x0 + (i + 1) * (x1 - x0) / nx
            b0, b1 = y0 + j * (y1 - y0) / ny, y0 + (j + 1) * (y1 - y0) / ny
            box(bm, tags, (a0 + 0.04, b0 + 0.04, 0.0), (a1 - 0.04, b1 - 0.04, 0.03), colours[(i + j) % len(colours)])


def speaker(bm, tags, x, y, h, detail):
    box(bm, tags, (x - 0.55, y - 0.45, 0.0), (x + 0.55, y + 0.45, h), "rubber")
    if detail:
        for z in (h * 0.3, h * 0.72):
            v.disc(bm, tags, (x, y - 0.45, z), 0.32, 8, 0.04, "graphite")


def party_alm(lod):
    """Mountain Party Alm: a big two-storey alpine hut in the middle of a wrap-around terrace; at the downhill front
    a raised DJ stage under a lighting truss with speaker stacks, an open dance floor in front of it, long tables on
    the sides and light posts with coloured string lights to the eaves."""
    d = lod == 0
    f = FRAMES[PARTY_ALM]
    bm, tags = bmesh.new(), {}
    wrap_deck(bm, tags, f, d)
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    eave = 6.4
    box(bm, tags, (x0, y0, 0.0), (x1, y1, 3.2), "stone" if not d else "timber-dark")
    box(bm, tags, (x0, y0, 3.2), (x1, y1, eave), "timber")
    if d:
        box(bm, tags, (x0 - 0.06, y0 - 0.06, 3.1), (x1 + 0.06, y1 + 0.06, 3.3), "timber-dark")
    D, cy = y1 - y0, (y0 + y1) / 2
    roof = dict(cx=0.0, cy=cy, length=x1 - x0, span=D, eave_z=eave, along="x", pitch=26.0, over_side=1.0,
                over_gable=0.8)
    ridge = gable_roof(bm, tags, **roof, ridge_cap=d)
    for a in (x0, x1):
        gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    # Front: wide doors to the bar, rows of windows, a long balcony with a red party banner.
    for x in (-3.0, 3.0):
        door(bm, tags, "front", y0, x, 0.0, w=2.0, h=2.6, canopy=False, detail=d)
    wall_slab(bm, tags, "front", y0, 0.0, 1.8, 0.4, 2.4, 0.0, 0.05, "lit-warm")
    for x in (-9.5, -6.5, 6.5, 9.5):
        window(bm, tags, "front", y0, x, 1.8, 1.6, 1.4, shutters=d, detail=d)
    for x in (-9.5, -6.5, -3.0, 0.0, 3.0, 6.5, 9.5):
        window(bm, tags, "front", y0, x, 4.8, 1.3, 1.2, shutters=d, detail=d)
    v.balcony(bm, tags, "front", y0, 0.0, 11.0, 3.3, depth=1.2, detail=d)
    wall_slab(bm, tags, "front", y0 - 1.2, 0.0, 5.0, 3.5, 4.3, 0.0, 0.08, "signal-red")
    letters(bm, tags, y0 - 1.28, 0.0, 3.9, 6 if d else 1, "lit-warm", h=0.45, depth=(0.0, 0.04))
    for side, pos in (("left", x0), ("right", x1)):
        for y in (-4.0, 0.0, 4.0):
            window(bm, tags, side, pos, y, 1.8, 1.4, 1.4, shutters=d, detail=d)
            window(bm, tags, side, pos, y, 4.8, 1.2, 1.2, shutters=d, detail=d)
    for x in (-8.0, 0.0, 8.0):
        window(bm, tags, "back", y1, x, 1.8, 1.4, 1.4, shutters=False, detail=d)
    v.chimney(bm, tags, -7.0, cy + 3.0, roof_top(roof, 3.0) - 0.6, ridge + 1.2, detail=d)
    # Downhill front of the ring: the DJ stage with its booth, truss with spots, and speaker stacks either side.
    fy0 = f.ty0 + 0.4          # outer (front) edge of the ring, inside the railing
    sy0, sy1 = fy0 + 0.2, fy0 + 3.0
    box(bm, tags, (-3.5, sy0, 0.0), (3.5, sy1, 0.8), "timber-dark", top="graphite")
    box(bm, tags, (-1.5, sy1 - 1.2, 0.8), (1.5, sy1 - 0.4, 1.9), "graphite", top="rubber")
    wall_slab(bm, tags, "back", sy1 - 1.2, 0.0, 1.4, 1.0, 1.7, 0.0, 0.04, "lit-cyan")  # booth front faces the floor
    if d:  # decks and a DJ-coloured laptop glow on the booth
        for x in (-0.8, 0.8):
            v.cylinder(bm, tags, x, sy1 - 0.8, 1.9, 1.95, 0.28, 10, "steel")
        box(bm, tags, (-0.2, sy1 - 1.0, 1.9), (0.2, sy1 - 0.7, 2.15), "lit-magenta")
    for x in (-3.3, 3.3):
        v.bar(bm, tags, (x, sy0 + 0.3, 0.8), (x, sy0 + 0.3, 5.0), 0.3, "galvanised")
        v.bar(bm, tags, (x, sy1 - 0.3, 0.8), (x, sy1 - 0.3, 5.0), 0.3, "galvanised")
    for yy in (sy0 + 0.3, sy1 - 0.3):
        v.bar(bm, tags, (-3.3, yy, 5.0), (3.3, yy, 5.0), 0.3, "galvanised")
    for i, x in enumerate((-2.4, -1.2, 0.0, 1.2, 2.4) if d else (-1.8, 1.8)):
        colour = ("lit-magenta", "lit-cyan", "lemon")[i % 3]
        box(bm, tags, (x - 0.2, sy0 + 0.15, 4.4), (x + 0.2, sy0 + 0.5, 4.85), colour)
        box(bm, tags, (x - 0.2, sy1 - 0.5, 4.4), (x + 0.2, sy1 - 0.15, 4.85), colour)
    for x in (-5.0, 5.0):
        speaker(bm, tags, x, sy0 + 1.0, 2.6 if d else 2.2, d)
    # The open dance floor between stage and building, light posts at the ring corners with string lights.
    dance_floor(bm, tags, -7.5, sy1 + 0.4, 7.5, f.by0 - 0.6, d)
    # Party anchors (design 6): the DJ behind the booth, spots on both truss bars, lamps on the corner posts; the floor.
    v.anchor("DJ", (0.0, sy1 - 1.7, 0.8))
    for i, x in enumerate((-2.4, -1.2, 0.0, 1.2, 2.4)):
        v.anchor(f"Lamp_{2 * i}", (x, sy0 + 0.33, 4.35))
        v.anchor(f"Lamp_{2 * i + 1}", (x, sy1 - 0.33, 4.35))
    for i, (x, y) in enumerate(((-f.W / 2 + 0.8, f.ty0 + 0.8), (f.W / 2 - 0.8, f.ty0 + 0.8), (-f.W / 2 + 0.8, f.ty1 - 0.8),
                               (f.W / 2 - 0.8, f.ty1 - 0.8))):
        v.anchor(f"Lamp_{10 + i}", (x, y, 5.7))
    v.area(0, -7.5, sy1 + 0.4, 7.5, f.by0 - 0.6)
    corners = ((-f.W / 2 + 0.8, f.ty0 + 0.8), (f.W / 2 - 0.8, f.ty0 + 0.8), (-f.W / 2 + 0.8, f.ty1 - 0.8),
               (f.W / 2 - 0.8, f.ty1 - 0.8))
    for x, y in corners:
        v.light_post(bm, tags, x, y, 5.5, d)
        box(bm, tags, (x - 0.25, y - 0.25, 5.5), (x + 0.25, y + 0.25, 5.8), "lit-warm")
    for (x, y), tx in ((corners[0], -6.0), (corners[1], 6.0)):
        v.string_lights(bm, tags, (x, y, 5.4), (tx, y0 - 0.6, eave - 0.2), 0.6, d,
                        colours=("lit-magenta", "lit-cyan", "lemon", "lit-warm"))
        v.string_lights(bm, tags, (x, y, 5.4), (0.0, sy0 + 0.3, 5.0), 0.5, d,
                        colours=("lit-cyan", "lit-magenta", "lit-warm"))
    # Long tables with benches on the side rings, and stand-up barrels at the back.
    for x in (-f.W / 2 + 4.0, f.W / 2 - 4.0):
        for y in ((-5.0, -1.0, 3.0, 7.0) if d else (1.0,)):
            v.table_set(bm, tags, x, y, 4.0, d)
    if d:
        for x in (-8.0, -4.0, 4.0, 8.0):
            v.cylinder(bm, tags, x, f.ty1 - 3.0, 0.0, 1.05, 0.38, 8, "timber-dark", top="timber")
    cap, cap_tags = bmesh.new(), {}
    v.roof_cap(cap, cap_tags, lod, roof)
    return bm, tags, cap, cap_tags


def snow_lounge(lod):
    """Snow Lounge: a flat-roofed timber-and-glass lounge in the middle of a wrap-around glass-railed terrace; at the
    downhill front a DJ booth with speakers facing an open dance area, white lounge sofas, fire bowls and cyan light
    columns round the ring."""
    d = lod == 0
    f = FRAMES[SNOW_LOUNGE]
    bm, tags = bmesh.new(), {}
    cap, cap_tags = bmesh.new(), {}
    wrap_deck(bm, tags, f, d, glass=True)
    x0, x1, y0, y1 = f.x0, f.x1, f.y0, f.y1
    box(bm, tags, (x0, y0 + 0.4, 0.0), (x1, y1, 4.6), "timber-dark")
    box(bm, tags, (x0, y0, 0.0), (x1, y0 + 0.4, 4.6), "glass")
    n = 10 if d else 4
    for i in range(n + 1):
        x = x0 + i * (x1 - x0) / n
        box(bm, tags, (x - 0.06, y0 - 0.04, 0.0), (x + 0.06, y0 + 0.1, 4.6), "detachable-steel")
    for side, pos in (("left", x0), ("right", x1)):
        wall_slab(bm, tags, side, pos, y0 + 3.0, 2.4, 0.3, 4.2, 0.0, 0.03, "glass")
        if d:
            for y in (-0.5, 3.0):
                wall_slab(bm, tags, side, pos, y, 0.05, 0.0, 4.6, 0.0, 0.05, "timber")
    v.flat_roof(bm, tags, cap, cap_tags, x0 - 0.2, y0 - 1.6, x1 + 0.2, y1 + 0.2, 4.6, parapet=0.0, swatch="slate")
    box(bm, tags, (x0 - 0.2, y0 - 1.62, 4.6), (x1 + 0.2, y0 - 1.52, 4.85), "lit-cyan")
    if d:
        for x in (x0 + 0.2, x1 - 0.2):  # slim steel columns under the roof overhang
            box(bm, tags, (x - 0.08, y0 - 1.4, 0.0), (x + 0.08, y0 - 1.24, 4.6), "detachable-steel")
    # Rooftop sign: a white board with cyan bars.
    wall_slab(bm, tags, "front", y0 - 1.0, 0.0, 3.8, 4.85, 5.85, 0.0, 0.12, "snow")
    letters(bm, tags, y0 - 1.12, 0.0, 5.35, 6 if d else 1, "lit-cyan", h=0.5, depth=(0.0, 0.04))
    door(bm, tags, "back", y1, 0.0, 0.0, w=1.8, h=2.4, canopy=False, detail=d)
    # Downhill front: the DJ booth (a white curved-front desk on a low riser) with speakers, facing the floor.
    fy0 = f.ty0 + 0.4
    box(bm, tags, (-2.6, fy0 + 0.2, 0.0), (2.6, fy0 + 2.2, 0.4), "graphite")
    box(bm, tags, (-1.4, fy0 + 0.9, 0.4), (1.4, fy0 + 1.7, 1.45), "cladding", top="rubber")
    wall_slab(bm, tags, "back", fy0 + 1.7, 0.0, 1.3, 0.55, 1.3, 0.0, 0.04, "lit-cyan")
    if d:
        for x in (-0.7, 0.7):
            v.cylinder(bm, tags, x, fy0 + 1.25, 1.45, 1.5, 0.26, 10, "steel")
    for x in (-3.4, 3.4):
        speaker(bm, tags, x, fy0 + 1.2, 2.2 if d else 1.8, d)
    # Light gantry over the booth: two masts and a beam with spots.
    for x in (-2.4, 2.4):
        v.bar(bm, tags, (x, fy0 + 0.5, 0.4), (x, fy0 + 0.5, 3.8), 0.2, "galvanised")
    v.bar(bm, tags, (-2.4, fy0 + 0.5, 3.8), (2.4, fy0 + 0.5, 3.8), 0.22, "galvanised")
    for i, x in enumerate((-1.6, -0.5, 0.5, 1.6) if d else (0.0,)):
        box(bm, tags, (x - 0.18, fy0 + 0.55, 3.35), (x + 0.18, fy0 + 0.9, 3.75), ("lit-cyan", "lit-magenta")[i % 2])
    dance_floor(bm, tags, -6.0, fy0 + 2.6, 6.0, f.by0 - 0.8, d, colours=("lit-cyan", "snow-shade", "lit-magenta"))
    # Party anchors (game-art-detail-food-and-drink design 6): the DJ behind the booth, the gantry spots and the light
    # columns as lamps, the open dance area.
    v.anchor("DJ", (0.0, fy0 + 0.55, 0.4))
    for i, x in enumerate((-1.6, -0.5, 0.5, 1.6)):
        v.anchor(f"Lamp_{i}", (x, fy0 + 0.72, 3.3))
    for i, (x, y) in enumerate(((-f.W / 2 + 0.7, f.ty0 + 0.7), (f.W / 2 - 0.7, f.ty0 + 0.7), (-f.W / 2 + 0.7, f.ty1 - 0.7),
                               (f.W / 2 - 0.7, f.ty1 - 0.7))):
        v.anchor(f"Lamp_{4 + i}", (x, y, 2.65))
    v.area(0, -6.0, fy0 + 2.6, 6.0, f.by0 - 0.8)
    # Lounge sofas and fire bowls on the side rings, cyan light columns at the ring corners and mid-sides.
    for s in (-1, 1):
        x = s * (f.W / 2 - 3.0)
        for y in ((-5.0, 0.0, 5.0) if d else (0.0,)):
            box(bm, tags, (x - 1.2, y - 0.5, 0.0), (x + 1.2, y + 0.5, 0.45), "cladding")
            box(bm, tags, (x + s * 0.9 - 0.3, y - 0.5, 0.45), (x + s * 0.9 + 0.3, y + 0.5, 0.9), "cladding")
            if d:
                v.cylinder(bm, tags, x - s * 1.6, y, 0.0, 0.5, 0.45, 8, "stone", top="rescue-orange")
    for x, y in ((-f.W / 2 + 0.7, f.ty0 + 0.7), (f.W / 2 - 0.7, f.ty0 + 0.7), (-f.W / 2 + 0.7, f.ty1 - 0.7),
                 (f.W / 2 - 0.7, f.ty1 - 0.7), (-f.W / 2 + 0.7, 0.0), (f.W / 2 - 0.7, 0.0)):
        box(bm, tags, (x - 0.15, y - 0.15, 0.0), (x + 0.15, y + 0.15, 2.4), "graphite")
        box(bm, tags, (x - 0.17, y - 0.17, 1.6), (x + 0.17, y + 0.17, 2.4), "lit-cyan")
    if d:
        v.string_lights(bm, tags, (-f.W / 2 + 0.7, f.ty0 + 0.7, 2.4), (-2.4, fy0 + 0.5, 3.8), 0.4, d,
                        colours=("lit-cyan", "lit-warm"))
        v.string_lights(bm, tags, (f.W / 2 - 0.7, f.ty0 + 0.7, 2.4), (2.4, fy0 + 0.5, 3.8), 0.4, d,
                        colours=("lit-cyan", "lit-warm"))
    return bm, tags, cap, cap_tags


VALLEY = [
    v.Design(PIZZERIA, FRAMES[PIZZERIA], BUDGETS[PIZZERIA], pizzeria, 3),
    v.Design(BIERSTUBE, FRAMES[BIERSTUBE], BUDGETS[BIERSTUBE], bierstube, 3),
    v.Design(KAESESTUBE, FRAMES[KAESESTUBE], BUDGETS[KAESESTUBE], kaesestube, 3),
    v.Design(BURGER, FRAMES[BURGER], BUDGETS[BURGER], burger_shack, 3),
    v.Design(STEAKHOUSE, FRAMES[STEAKHOUSE], BUDGETS[STEAKHOUSE], steakhouse, 4),
    v.Design(NOODLE, FRAMES[NOODLE], BUDGETS[NOODLE], noodle_bar, 4),
    v.Design(GOURMET, FRAMES[GOURMET], BUDGETS[GOURMET], gourmet, 4),
    v.Design(CREPERIE, FRAMES[CREPERIE], BUDGETS[CREPERIE], creperie, 4),
    v.Design(SCHNAPPS, FRAMES[SCHNAPPS], BUDGETS[SCHNAPPS], schnapps_huette, 5),
    v.Design(VINOTHEK, FRAMES[VINOTHEK], BUDGETS[VINOTHEK], vinothek, 5),
    v.Design(IRISH, FRAMES[IRISH], BUDGETS[IRISH], irish_pub, 5),
    v.Design(IGLOO, FRAMES[IGLOO], BUDGETS[IGLOO], igloo_bar, 5),
    v.Design(KARAOKE, FRAMES[KARAOKE], BUDGETS[KARAOKE], karaoke_bar, 5),
]
SLOPESIDE = [
    v.Design(PARTY_ALM, FRAMES[PARTY_ALM], BUDGETS[PARTY_ALM], party_alm, 6),
    v.Design(SNOW_LOUNGE, FRAMES[SNOW_LOUNGE], BUDGETS[SNOW_LOUNGE], snow_lounge, 6),
]
DESIGNS = VALLEY + SLOPESIDE
