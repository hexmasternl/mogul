"""The four retail designs at the look-and-feel detail level (game-art-detail-retail; retail-models spec), built from
the shared building parts (`building_parts`, as `k`) on the detail kit, with the report, the review set and the FBX
export. The layout (BODY, FOOTPRINT, NAMES, sign and rack positions, object names) is the one of
game-play-ski-rental-and-shop; the walls, windows, door, roof, snow and props come from the shared kit, the
retail parts (display window, counter window, awning, signs, racks) are built here from kit primitives.

Headless (regenerates retail.blend, report.txt, the review set and the four FBX files):
    blender -b --factory-startup --python art/blender/buildings/retail/build_retail.py
        [-- --no-export --no-bake --no-save --review --only <Name>]

Frame (Blender) while building, as the ski school and the apartments: X = width, Y = depth with the FRONT
(forecourt, entrance) at -Y, Z up, pivot at the footprint centre on the floor. The finished bmesh is turned 180 deg
about Z before `mb.finish`, so the forecourt faces Unity +Z.

Each building is an empty "Retail_<Kind>" with four children:
    Retail_<Kind>_LOD0 / _LOD1              body (MogulDetail_* + MogulDetailRoof, roof slot first)
    Retail_<Kind>_SnowCap_LOD0 / _LOD1      Heavy snow (roof cap, rolls, icicles and on LOD0 the banks), mb.split_snow
The distant level is the impostor baked in Unity (RetailPrefabBuilder).

Designs (RetailCatalogue.cs; footprint width x depth, forecourt included):
- Ski rental 16 x 12 (village): stone plinth, plaster ground floor, plank upper storey, a wide display window with
  skis and boards, a wide door under a canopy, the blue RENTAL board with crossed skis, a blue blade sign, a two-bay ski
  and board rack, a boot-drying sign, a bench and wheelie bins.
- Slope-side rental 10 x 8: the one-storey plank sibling with a counter window (counter board, propped shutter,
  skis on the back wall), the same blue board, a ski rack, a boot rack and a bench.
- Sports shop 14 x 10 (village): two display windows with jackets on a rail and skis, a striped awning over them,
  the red SHOP board with a shopping bag, a red blade sign, a ski rack, an A-frame sign board, a bench and a sledge.
- Slope-side shop 8 x 6: the one-storey sibling with a counter window and a small display window, the same awning and
  red board, a ski rack, an A-frame sign board and a rubbish bin.

Retail never lights (building-night-lights, design 3): the glass faces and the lantern carry window seed 0 (the
export writes no night light, `mb.export_fbx(dark=True)`), no `lit` kind is used and no light pool is drawn.
The display glass is clear: the pane sits 11 cm behind the wall face as a transom light above the display and as
glint strips across the lower lights (the detail shader's glass is opaque; a full pane would hide the display).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings"), os.path.join(ART, "buildings", "apartments"),
          os.path.join(ART, "services", "ski-school")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import building_parts as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402
import ski_kit as s  # noqa: E402

COLLECTION = "Retail"
BLEND = os.path.join(HERE, "retail.blend")
EXPORT_FOLDER = os.path.join("Buildings", "Retail")
SKI_RENTAL, SLOPE_RENTAL = "Retail_SkiRental", "Retail_SlopeSideRental"
SPORTS_SHOP, SLOPE_SHOP = "Retail_SportsShop", "Retail_SlopeSideShop"
NAMES = (SKI_RENTAL, SLOPE_RENTAL, SPORTS_SHOP, SLOPE_SHOP)
FOOTPRINT = {SKI_RENTAL: (16.0, 12.0), SLOPE_RENTAL: (10.0, 8.0), SPORTS_SHOP: (14.0, 10.0), SLOPE_SHOP: (8.0, 6.0)}
ELEMENT = {SKI_RENTAL: "retail-village", SLOPE_RENTAL: "retail-slope", SPORTS_SHOP: "retail-village",
           SLOPE_SHOP: "retail-slope"}
BUDGET = {SKI_RENTAL: 10000, SLOPE_RENTAL: 6000, SPORTS_SHOP: 10000, SLOPE_SHOP: 6000}  # LOD0 incl. Heavy snow
LOD1_SHARE = 0.3
REVIEW_X = {SKI_RENTAL: -27.0, SLOPE_RENTAL: -11.0, SPORTS_SHOP: 3.0, SLOPE_SHOP: 16.0}

# Body (walls) per design: x half width, front wall y0, back wall y1, eave height, storeys (1 = planks only).
BODY = {
    SKI_RENTAL: dict(hw=6.6, y0=-1.6, y1=5.0, eave=5.4, storeys=2),
    SLOPE_RENTAL: dict(hw=4.0, y0=-1.0, y1=3.1, eave=3.4, storeys=1),
    SPORTS_SHOP: dict(hw=5.8, y0=-1.2, y1=4.1, eave=5.2, storeys=2),
    SLOPE_SHOP: dict(hw=3.3, y0=-0.6, y1=2.15, eave=3.2, storeys=1),
}
OVER_SIDE, OVER_GABLE, PITCH = 0.5, 0.45, 25.0
FLOOR2 = 3.2                       # top of the plaster ground floor on the two-storey designs
BASE = {1: 0.35, 2: 0.45}          # plinth top = door threshold

RENTAL, SHOP = ("rental-blue", "plain"), ("signal-red", "plain")
WHITE = ("snow", "plain")
DARK = k.DARK
DARK_TOP = k.DARK_TOP
GLASS = ("glass", "glass")
LANTERN = ("cab-glass", "plain")          # the unlit lantern glass: dark, and not window glass
STEEL = k.STEEL
PLINTH = {1: k.ROUGHCAST, 2: k.CUT_STONE}
DISPLAY_BACK = ("snow", "plain")            # bright back board (never `lit`): reads as a shop interior by day
DISPLAY_SIDE = ("plaster", "plain")
SHELF = ("timber-light", "planks_h")
COUNTER = ("timber", "planks_h")
SKI_COLOURS = ("lemon", "signal-red", "turquoise", "rental-blue", "lime", "pink", "navy", "lift-orange", "snow")
BOARD_COLOURS = ("graphite", "turquoise", "lemon", "pink", "lift-orange")
JACKET_COLOURS = ("signal-red", "turquoise", "lemon", "navy", "lime", "pink", "lift-orange")
PROPS = {}                          # name -> [(kind, x, y)] on LOD0, for the report


def record(b, name, kind, x, y):
    if b.detail:
        PROPS.setdefault(name, []).append((kind, x, y))


# --- lettering and marks -----------------------------------------------------------------------------------------

GLYPHS = dict(s.GLYPHS)
GLYPHS.update({
    "R": [(0, 0, 1, 5), (1, 4, 2, 5), (2, 3, 3, 4), (1, 2, 2, 3), (2, 0, 3, 2)],
    "E": [(0, 0, 1, 5), (1, 4, 3, 5), (1, 2, 2.5, 3), (1, 0, 3, 1)],
    "N": [(0, 0, 1, 5), (1, 4, 2, 5), (2, 0, 3, 4)],
    "T": [(0, 4, 3, 5), (1, 0, 2, 4)],
    "A": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 4, 2, 5), (1, 2, 2, 3)],
    "P": [(0, 0, 1, 5), (1, 4, 3, 5), (2, 2, 3, 4), (1, 2, 2, 3)],
})


def lettering(bm, side, pos, text, a, z0, unit, d0, d1, tag=WHITE):
    adv = 4 * unit
    x = a - (len(text) * adv - unit) / 2
    for ch in text:
        for a0, b0, a1, b1 in GLYPHS.get(ch, []):
            dk.wbox(bm, side, pos, x + a0 * unit, x + a1 * unit, z0 + b0 * unit, z0 + b1 * unit, d0, d1, tag)
        x += adv


def wall_bar(bm, side, pos, a, z, length, width, angle, d0, d1, tag):
    """A flat bar on a wall turned `angle` degrees in the wall plane (crossed skis, bag handle)."""
    al, out = dk.along_vec(side), dk.OUT[side]
    c, sn = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    ex = al * c + Vector((0, 0, 1)) * sn
    ey = -al * sn + Vector((0, 0, 1)) * c
    centre = dk.wall_point(side, pos, a, z, (d0 + d1) / 2)
    return dk._obox(bm, centre, (ex, ey, out), (length / 2, width / 2, (d1 - d0) / 2), tag)


def board(b, side, pos, a, z0, z1, half_w, tag, frame=WHITE, d=0.07):
    """A bevelled sign board (1 cm bevel) on the wall with a 4 cm white frame; its top takes a snow roll."""
    bm = b.bm
    dk.wbox(bm, side, pos, a - half_w, a + half_w, z0, z1, 0.0, d, tag, c=0.01, lod=b.lod)
    if b.detail:
        for l, r, lo, hi in ((a - half_w, a + half_w, z0, z0 + 0.04), (a - half_w, a + half_w, z1 - 0.04, z1),
                             (a - half_w, a - half_w + 0.04, z0, z1), (a + half_w - 0.04, a + half_w, z0, z1)):
            dk.wbox(bm, side, pos, l, r, lo, hi, d, d + 0.015, frame)
    b.roll(k.P(side, pos, a - half_w + 0.05, z1, d / 2), k.P(side, pos, a + half_w - 0.05, z1, d / 2), 0.1, 0.09)


def rental_board(b, side, pos, a, z0, z1, half_w):
    """The blue RENTAL board: white crossed skis at the left end, RENTAL in white block letters."""
    board(b, side, pos, a, z0, z1, half_w, RENTAL)
    h = z1 - z0
    d0, d1 = 0.085, 0.1
    mark = a - half_w + h * 0.62
    size = h * 0.92
    for ang in (62.0, 118.0):
        wall_bar(b.bm, side, pos, mark, (z0 + z1) / 2, size, 0.13 * size, ang, d0, d1, WHITE)
    unit = min(h * 0.55 / 5, (2 * half_w - h * 1.35) / (6 * 4))
    if b.detail:
        lettering(b.bm, side, pos, "RENTAL", a + h * 0.62, (z0 + z1) / 2 - 2.5 * unit, unit, d0, d1)
    else:
        dk.wbox(b.bm, side, pos, a + h * 0.62 - 11.5 * unit, a + h * 0.62 + 11.5 * unit, (z0 + z1) / 2 - 1.5 * unit,
                (z0 + z1) / 2 + 1.5 * unit, d0, d1, WHITE)


def shop_board(b, side, pos, a, z0, z1, half_w):
    """The red SHOP board: a white shopping bag with its handle at the left end, SHOP in white block letters."""
    board(b, side, pos, a, z0, z1, half_w, SHOP)
    h = z1 - z0
    d0, d1 = 0.085, 0.1
    mark = a - half_w + h * 0.6
    bw, bh = h * 0.5, h * 0.48
    zb = z0 + h * 0.14
    dk.wbox(b.bm, side, pos, mark - bw / 2, mark + bw / 2, zb, zb + bh, d0, d1, WHITE)
    if b.detail:   # handle: two posts and a top bar
        t = h * 0.06
        for sg in (-1, 1):
            dk.wbox(b.bm, side, pos, mark + sg * bw * 0.25 - t / 2, mark + sg * bw * 0.25 + t / 2, zb + bh,
                    zb + bh + h * 0.17, d0, d1, WHITE)
        dk.wbox(b.bm, side, pos, mark - bw * 0.25 - t / 2, mark + bw * 0.25 + t / 2, zb + bh + h * 0.17 - t,
                zb + bh + h * 0.17, d0, d1, WHITE)
    unit = min(h * 0.55 / 5, (2 * half_w - h * 1.3) / (4 * 4))
    if b.detail:
        lettering(b.bm, side, pos, "SHOP", a + h * 0.6, (z0 + z1) / 2 - 2.5 * unit, unit, d0, d1)
    else:
        dk.wbox(b.bm, side, pos, a + h * 0.6 - 7.5 * unit, a + h * 0.6 + 7.5 * unit, (z0 + z1) / 2 - 1.5 * unit,
                (z0 + z1) / 2 + 1.5 * unit, d0, d1, WHITE)


def blade_sign(b, x, y0, z0, z1, depth, tag, rental):
    """A bevelled board standing out from the front wall on a steel bracket, its mark on both faces."""
    bm = b.bm
    dk.beam(bm, (x, y0, z1 + 0.09), (x, y0 - depth - 0.12, z1 + 0.09), 0.04, 0.04, STEEL)
    if b.detail:
        dk.beam(bm, (x, y0, z1 - 0.35), (x, y0 - 0.45, z1 + 0.09), 0.03, 0.03, STEEL)
    y_a, y_b = y0 - 0.22, y0 - depth
    dk.cbox(bm, (x - 0.05, y_b, z0), (x + 0.05, y_a, z1), tag, c=0.01, lod=b.lod)
    zc, yc = (z0 + z1) / 2, (y_a + y_b) / 2
    hh = (z1 - z0)
    for side, pos in (("left", x - 0.05), ("right", x + 0.05)):
        if rental:
            for ang in (62.0, 118.0):
                wall_bar(bm, side, pos, yc, zc, hh * 0.8, hh * 0.1, ang, 0.0, 0.012, WHITE)
        else:
            dk.wbox(bm, side, pos, yc - hh * 0.2, yc + hh * 0.2, zc - hh * 0.25, zc + hh * 0.12, 0.0, 0.012, WHITE)
            if b.detail:
                dk.wbox(bm, side, pos, yc - hh * 0.11, yc + hh * 0.11, zc + hh * 0.12, zc + hh * 0.26, 0.0, 0.012,
                        WHITE)
    b.roll((x, y_a - 0.03, z1), (x, y_b + 0.03, z1), 0.1, 0.08)


# --- display window, counter window, awning ---------------------------------------------------------------------


def _quad(bm, side, pos, pts, tag, out):
    return dk._poly(bm, [k.P(side, pos, a, z, d) for a, z, d in pts], tag, out)


def opening_box(b, side, pos, l, r, z0, z1, depth, back, sides):
    """The room behind an opening, from the end of the 18 cm reveal to `depth` behind the wall face: a back wall
    facing out and the two cheeks, floor and ceiling facing in (so nothing is seen through the building)."""
    bm, al, out, up = b.bm, dk.along_vec(side), dk.OUT[side], k.UP
    r0, r1 = -dk.REVEAL, -depth
    _quad(bm, side, pos, [(l, z0, r1), (r, z0, r1), (r, z1, r1), (l, z1, r1)], back, out)
    _quad(bm, side, pos, [(l, z0, r0), (l, z1, r0), (l, z1, r1), (l, z0, r1)], sides, al)
    _quad(bm, side, pos, [(r, z0, r0), (r, z1, r0), (r, z1, r1), (r, z0, r1)], sides, -al)
    _quad(bm, side, pos, [(l, z0, r0), (r, z0, r0), (r, z0, r1), (l, z0, r1)], sides, up)
    _quad(bm, side, pos, [(l, z1, r0), (r, z1, r0), (r, z1, r1), (l, z1, r1)], sides, -up)


def sill(b, side, pos, l, r, z, d0=-0.11, d1=0.09, roll=True):
    dk.wbox(b.bm, side, pos, l - 0.12, r + 0.12, z - 0.07, z, d0, d1, DARK, c=0.012, lod=b.lod)
    _quad(b.bm, side, pos, [(l - 0.12, z + 0.003, -0.04), (r + 0.12, z + 0.003, -0.04), (r + 0.12, z + 0.003, 0.09),
                            (l - 0.12, z + 0.003, 0.09)], DARK_TOP, k.UP)
    if roll:
        b.roll(k.P(side, pos, l - 0.12, z, 0.0), k.P(side, pos, r + 0.12, z, 0.0), 0.16, 0.09)


def skis_on_wall(bm, side, pos, l, r, z0, z1, d, seed, boards=True, step=0.2):
    """Skis (narrow) and boards (wide) standing on a wall `d` m from the face, in mixed palette colours."""
    a, i = l + 0.12, seed
    while a < r - 0.1:
        if boards and i % 4 == 3:
            w = 0.26
            col = (BOARD_COLOURS[(i // 4) % len(BOARD_COLOURS)], "plain")
            dk.wbox(bm, side, pos, a, a + w, z0, z0 + (z1 - z0) * 0.85, d, d + 0.025, col)
            a += w + 0.1
        else:
            col = (SKI_COLOURS[i % len(SKI_COLOURS)], "plain")
            for da in (0.0, 0.09):
                dk.wbox(bm, side, pos, a + da, a + da + 0.07, z0, z1 - (0.05 if da else 0.0), d, d + 0.02, col)
            a += step + 0.06
        i += 1


def jackets(bm, side, pos, l, r, z_rail, d, seed):
    """Jackets hanging from a steel rail `d` m from the face: a body and two sleeves each."""
    dk.wbox(bm, side, pos, l + 0.05, r - 0.05, z_rail - 0.02, z_rail + 0.02, d - 0.02, d + 0.02, STEEL)
    n = max(2, int((r - l - 0.1) / 0.42))
    for i in range(n):
        a = l + 0.05 + (i + 0.5) * (r - l - 0.1) / n
        col = (JACKET_COLOURS[(i + seed) % len(JACKET_COLOURS)], "plain")
        dk.wbox(bm, side, pos, a - 0.16, a + 0.16, z_rail - 0.75, z_rail - 0.06, d - 0.05, d + 0.04, col)
        dk.wbox(bm, side, pos, a - 0.24, a + 0.24, z_rail - 0.5, z_rail - 0.1, d - 0.04, d + 0.03, col)


def display_window(b, side, pos, a, w, z0, z1, show, seed=0):
    """A shop window in an opening `storey` cut: glass 11 cm behind the face (transom light and glint strips; the
    lower lights clear), frame, mullions about every 1.2 m, trim, sill; 35 cm behind the glass the back board with
    the display (`show`: "jackets" = jackets on a rail and skis, "skis" = skis and boards) and a display shelf.
    LOD1: one glass pane and the sill (no display items)."""
    bm, lod = b.bm, b.lod
    l, r = a - w / 2, a + w / 2
    gd = -0.11
    out = dk.OUT[side]
    sill(b, side, pos, l, r, z0)
    if not b.detail:
        _quad(bm, side, pos, [(l, z0, gd), (r, z0, gd), (r, z1, gd), (l, z1, gd)], GLASS, out)
        return
    zt = z1 - 0.42                                     # transom
    _quad(bm, side, pos, [(l, zt, gd), (r, zt, gd), (r, z1, gd), (l, z1, gd)], GLASS, out)
    n = max(2, round(w / 1.2))
    lights = [(l + (r - l) * i / n, l + (r - l) * (i + 1) / n) for i in range(n)]
    for l0, r0 in lights:   # one thin glint strip across each lower light
        for f0, f1 in ((0.2, 0.3),):
            sw = (r0 - l0)
            _quad(bm, side, pos, [(l0 + sw * f0, z0 + 0.05, gd), (l0 + sw * (f0 + 0.05), z0 + 0.05, gd),
                                  (l0 + sw * (f1 + 0.35), zt - 0.05, gd), (l0 + sw * (f1 + 0.3), zt - 0.05, gd)],
                  GLASS, out)
    fw, frame = 0.07, DARK
    dk.wbox(bm, side, pos, l, l + fw, z0, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, r - fw, r, z0, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, z1 - fw, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, z0, z0 + fw, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, zt - 0.03, zt + 0.03, -0.12, -0.06, frame)
    for i in range(1, n):
        m = l + (r - l) * i / n
        dk.wbox(bm, side, pos, m - 0.035, m + 0.035, z0 + fw, zt, -0.12, -0.06, frame)
    dk.wbox(bm, side, pos, l - 0.1, l, z0, z1, 0.0, 0.03, DARK)          # side trim
    dk.wbox(bm, side, pos, r, r + 0.1, z0, z1, 0.0, 0.03, DARK)
    dk.wbox(bm, side, pos, l - 0.1, r + 0.1, z1, z1 + 0.13, 0.0, 0.04, DARK)
    dk.wbox(bm, side, pos, l - 0.12, r + 0.12, z1 + 0.13, z1 + 0.155, 0.0, 0.06, DARK)
    # the display: back board 35 cm behind the glass, shelf, items
    depth = -gd + 0.35
    opening_box(b, side, pos, l, r, z0, z1, depth, DISPLAY_BACK, DISPLAY_SIDE)
    dk.wbox(bm, side, pos, l, r, z0, z0 + 0.32, -depth, -depth + 0.24, SHELF, c=0.008)
    back = -depth + 0.005
    if show == "jackets":
        half = (l + r) / 2
        jackets(bm, side, pos, l, half - 0.05, zt - 0.08, back + 0.12, seed)
        skis_on_wall(bm, side, pos, half + 0.05, r - 0.05, z0 + 0.32, zt - 0.1, back, seed, boards=False)
        for i, x in enumerate((l + 0.35, r - 0.4)):   # folded jumpers on the shelf
            col = (JACKET_COLOURS[(seed + 3 + i) % len(JACKET_COLOURS)], "plain")
            dk.wbox(bm, side, pos, x - 0.18, x + 0.18, z0 + 0.32, z0 + 0.44, -depth + 0.04, -depth + 0.2, col)
    else:
        skis_on_wall(bm, side, pos, l + 0.05, r - 0.05, z0 + 0.32, zt - 0.05, back, seed, boards=True)
        for i, x in enumerate((l + 0.4, (l + r) / 2, r - 0.4)):   # boots on the shelf
            col = (BOARD_COLOURS[(seed + i) % len(BOARD_COLOURS)], "plain")
            dk.wbox(bm, side, pos, x - 0.14, x + 0.14, z0 + 0.32, z0 + 0.6, -depth + 0.05, -depth + 0.2, col)


def counter_window(b, side, pos, a, w, z0, z1, show, seed=0):
    """A counter window in an opening `storey` cut (sill at 0.95 m): a 40 cm counter board on two brackets, a
    top-hinged planks_v shutter propped open on two steel struts, a dark back wall 0.6 m in with skis or jackets."""
    bm, lod = b.bm, b.lod
    l, r = a - w / 2, a + w / 2
    out, up = dk.OUT[side], k.UP
    dk.wbox(bm, side, pos, l - 0.1, r + 0.1, z0 - 0.06, z0, -0.2, 0.4, COUNTER, c=0.01, lod=lod,
            over={"+z": ("timber", "planks_h", True)})
    b.roll(k.P(side, pos, l - 0.05, z0, 0.22), k.P(side, pos, r + 0.05, z0, 0.22), 0.3, 0.1, lod1=True, profile=1)
    if b.detail:
        for x in (l + 0.15, r - 0.15):
            dk.beam(bm, k.P(side, pos, x, z0 - 0.45, 0.0), k.P(side, pos, x, z0 - 0.06, 0.34), 0.05, 0.05, DARK)
    # shutter: hinged at the head, swung out 70 deg from hanging
    ang = math.radians(70.0)
    sl = z1 - z0 + 0.1
    dirv = (-up * math.cos(ang) + out * math.sin(ang)).normalized()
    hinge = k.P(side, pos, a, z1 + 0.08, 0.05)
    tip = hinge + dirv * sl
    al = dk.along_vec(side)
    nrm = al.cross(dirv).normalized()
    if nrm.dot(up) < 0:
        nrm = -nrm
    dk._obox(bm, (hinge + tip) / 2, (al, dirv, nrm), ((w + 0.2) / 2, sl / 2, 0.025), ("timber", "planks_v"),
             )
    b.roll(tip - al * (w / 2) + nrm * 0.03 - dirv * 0.15, tip + al * (w / 2) + nrm * 0.03 - dirv * 0.15, 0.2, 0.08)
    if b.detail:
        for x in (l + 0.1, r - 0.1):
            foot = k.P(side, pos, x, z0 + 0.25, 0.0)
            end = tip + al * (x - a) - nrm * 0.03
            dk.tube(bm, [foot, end], 0.015, STEEL, sides=4)
        dk.wbox(bm, side, pos, l - 0.1, r + 0.1, z1, z1 + 0.13, 0.0, 0.05, DARK)
        dk.wbox(bm, side, pos, l - 0.1, l, z0, z1, 0.0, 0.03, DARK)
        dk.wbox(bm, side, pos, r, r + 0.1, z0, z1, 0.0, 0.03, DARK)
    depth = 0.6
    opening_box(b, side, pos, l, r, z0, z1, depth, DARK, DARK)
    if b.detail:
        if show == "jackets":
            jackets(b.bm, side, pos, l, r, z1 - 0.1, -depth + 0.12, seed)
        else:
            skis_on_wall(b.bm, side, pos, l, r, z0 + 0.02, z1 - 0.05, -depth + 0.005, seed, boards=True, step=0.3)
    b.gap(side, l - 0.5, r + 0.5)


def awning(b, side, pos, a, w, z_top, depth, drop, arms=2):
    """A striped canvas awning lofted out from the wall with a 6 cm sag, stripes alternating signal-red and white
    (about 0.5 m), a scalloped valance, steel arms; a snow roll on the canvas. LOD1: one flat red slab."""
    bm, lod = b.bm, b.lod
    l, r = a - w / 2, a + w / 2
    if not b.detail:
        p0, p1 = k.P(side, pos, l, z_top, 0.0), k.P(side, pos, r, z_top, 0.0)
        q1, q0 = k.P(side, pos, r, z_top - drop, depth), k.P(side, pos, l, z_top - drop, depth)
        dk._poly(bm, [p0, p1, q1, q0], SHOP, k.UP)
        dk._poly(bm, [p0, q0, q1, p1], SHOP, -k.UP)
        dk._poly(bm, [q0, q1, q1 - k.UP * 0.25, q0 - k.UP * 0.25], SHOP, dk.OUT[side])
        b.roll(k.P(side, pos, l + 0.1, z_top - drop * 0.6 + 0.01, depth * 0.6),
               k.P(side, pos, r - 0.1, z_top - drop * 0.6 + 0.01, depth * 0.6), 0.25, 0.1, lod1=True, profile=1)
        return
    n = max(3, round(w / 0.5))
    ts = (0.0, 0.5, 1.0)
    sag = 0.06

    def pt(aa, t, under=0.0):
        z = z_top - drop * t - sag * 4 * t * (1 - t) - under
        return k.P(side, pos, aa, z, depth * t)

    out = dk.OUT[side]
    for i in range(n):
        a0, a1 = l + w * i / n, l + w * (i + 1) / n
        tag = SHOP if i % 2 == 0 else WHITE
        for j in range(len(ts) - 1):
            t0, t1 = ts[j], ts[j + 1]
            dk._poly(bm, [pt(a0, t0), pt(a1, t0), pt(a1, t1), pt(a0, t1)], tag, k.UP + out * 0.4)
            dk._poly(bm, [pt(a0, t0, 0.02), pt(a0, t1, 0.02), pt(a1, t1, 0.02), pt(a1, t0, 0.02)], tag, -k.UP)
        # scalloped valance: the stripe's lower edge dips in the middle
        e0, e1, em = pt(a0, 1.0), pt(a1, 1.0), pt((a0 + a1) / 2, 1.0)
        vz = 0.22
        down = Vector((0, 0, -1))
        dk._poly(bm, [e0, e0 + down * vz, em + down * (vz + 0.07), e1 + down * vz, e1], tag, out)
        dk._poly(bm, [e1, e1 + down * vz, em + down * (vz + 0.07), e0 + down * vz, e0], tag, -out)
    xs = [l + 0.08, r - 0.08] if arms == 2 else [l + 0.08, a, r - 0.08]
    for x in xs:
        dk.tube(bm, [k.P(side, pos, x, z_top - 0.75, 0.0), pt(x, 1.0, 0.04)], 0.018, STEEL, sides=5)
        dk.tube(bm, [k.P(side, pos, x, z_top - 0.02, 0.0), pt(x, 0.5, 0.04)], 0.014, STEEL, sides=4)
    dk.wbox(bm, side, pos, l - 0.05, r + 0.05, z_top - 0.02, z_top + 0.1, 0.0, 0.08, DARK, c=0.008)   # head rail
    b.roll(pt(l + 0.15, 0.55), pt(r - 0.15, 0.55), 0.35, 0.12)


# --- props --------------------------------------------------------------------------------------------------------


def ski_board_rack(b, name, x0, x1, y, seed=0):
    """The shared mixed rack (skis, boards, poles on a rail at 1.1 m), its gap in the bank."""
    s.mixed_rack(b, x0, x1, y, seed=seed)
    b.gap("front", x0 - 0.4, x1 + 0.4)
    record(b, name, "ski and board rack", (x0 + x1) / 2, y)


def boot_rack(b, name, side, pos, a):
    """A low two-rail boot rack against the wall with four pairs of boots (LOD0)."""
    if not b.detail:
        return
    bm = b.bm
    for x in (a - 0.6, a + 0.6):
        dk.cbox(bm, k.P(side, pos, x - 0.03, 0.0, 0.05), k.P(side, pos, x + 0.03, 0.7, 0.4), DARK)
    for z in (0.3, 0.62):
        dk.cbox(bm, k.P(side, pos, a - 0.62, z, 0.05), k.P(side, pos, a + 0.62, z + 0.04, 0.4), ("timber", "planks_h"))
    for i in range(4):
        col = (BOARD_COLOURS[i % len(BOARD_COLOURS)], "plain")
        for j, dx in enumerate((-0.07, 0.07)):
            x = a - 0.45 + i * 0.3 + dx
            z = 0.34 if i % 2 == 0 else 0.66
            dk.cbox(bm, k.P(side, pos, x - 0.05, z, 0.1), k.P(side, pos, x + 0.05, z + 0.24, 0.36), col)
    b.roll(k.P(side, pos, a - 0.6, 0.66, 0.22), k.P(side, pos, a + 0.6, 0.66, 0.22), 0.3, 0.06)
    record(b, name, "boot rack", *k.P(side, pos, a, 0.0, 0.25).xy)


def boot_drying_sign(b, name, side, pos, a, z):
    """A small blue board with a white boot and three drying waves (the boot-drying room), on the wall (LOD0)."""
    if not b.detail:
        return
    bm = b.bm
    dk.wbox(bm, side, pos, a - 0.32, a + 0.32, z, z + 0.5, 0.0, 0.04, RENTAL, c=0.008)
    dk.wbox(bm, side, pos, a - 0.18, a - 0.06, z + 0.1, z + 0.36, 0.04, 0.05, WHITE)     # boot shaft
    dk.wbox(bm, side, pos, a - 0.18, a + 0.04, z + 0.1, z + 0.18, 0.04, 0.05, WHITE)     # foot
    for i in range(3):
        aa = a + 0.08 + i * 0.07
        dk.wbox(bm, side, pos, aa, aa + 0.03, z + 0.22, z + 0.42, 0.04, 0.05, WHITE)
    record(b, name, "boot-drying sign", *k.P(side, pos, a, 0.0, 0.1).xy)


def a_frame(b, name, x, y, tag, seed=0):
    """An A-frame sign board (0.6 x 1.0 m) standing in the forecourt, its sign colour on both faces (LOD0)."""
    if not b.detail:
        return
    bm = b.bm
    for sg in (-1, 1):
        foot = Vector((x, y + sg * 0.3, 0.0))
        top = Vector((x, y + sg * 0.03, 1.0))
        d = (top - foot).normalized()
        nrm = Vector((1, 0, 0)).cross(d).normalized() * (-sg)
        if nrm.dot(Vector((0, sg, 0))) < 0:
            nrm = -nrm
        dk._obox(bm, (foot + top) / 2, (Vector((1, 0, 0)), d, nrm), (0.3, (top - foot).length / 2, 0.015),
                 ("timber-dark", "planks_v"), c=0.006)
        mid = (foot + top) / 2 + nrm * 0.017
        dk._obox(bm, mid, (Vector((1, 0, 0)), d, nrm), (0.24, 0.36, 0.003), tag)
        dk._obox(bm, mid + d * 0.12 + nrm * 0.004, (Vector((1, 0, 0)), d, nrm), (0.16, 0.05, 0.002), WHITE)
    b.roll((x - 0.28, y, 1.0), (x + 0.28, y, 1.0), 0.1, 0.06)
    record(b, name, "A-frame sign board", x, y)


def rubbish_bin(b, name, x, y):
    """A round graphite bin on a post with a lid (LOD0)."""
    if not b.detail:
        return
    dk.tube(b.bm, [(x, y, 0.0), (x, y, 0.35)], 0.04, ("graphite", "metal"), sides=5)
    dk.tube(b.bm, [(x, y, 0.35), (x, y, 0.95)], 0.22, ("motor-green", "metal"), sides=8)
    dk.tube(b.bm, [(x, y, 0.95), (x, y, 1.0)], 0.24, ("graphite", "metal"), sides=8)
    b.roll((x - 0.15, y, 1.0), (x + 0.15, y, 1.0), 0.3, 0.1)
    record(b, name, "rubbish bin", x, y)


def prop(b, name, kind, side, pos, a, d=0.15, **kw):
    k.prop(b, kind, side, pos, a, d=d, **kw)
    record(b, name, kind.replace("_", " "), *k.P(side, pos, a, 0.0, d + 0.3).xy)


# --- building -----------------------------------------------------------------------------------------------------


def banks(b, name, x0, x1, y0, y1):
    """Heavy banks along the four walls inside the footprint where it can, leaving the recorded gaps (doors,
    counter windows, racks); into the body bmesh (snow faces: split into the cap). LOD0 only."""
    if not b.detail:
        return
    fw, fd = FOOTPRINT[name]
    lines = {}
    for side, wall, edge in (("front", y0, -fd / 2), ("back", y1, fd / 2), ("left", x0, -fw / 2), ("right", x1, fw / 2)):
        room = abs(edge - wall)
        sg = 1 if edge > wall else -1
        c = wall + sg * max(0.45, min(0.8, room * 0.5))
        width = 1.2 if room > 1.2 else 0.9
        if side in ("front", "back"):
            q0, q1 = Vector((x0 - 0.5, c, 0)), Vector((x1 + 0.5, c, 0))
        else:
            q0, q1 = Vector((c, y0 - 0.5, 0)), Vector((c, y1 + 0.5, 0))
        lines[side] = (q0, q1, width, 0.4)
    for i, side in enumerate(k.SIDES):
        q0, q1, w, h = lines[side]
        a0 = q0.x if side in ("front", "back") else q0.y
        length = (q1 - q0).length
        gaps = sorted((g0 - a0, g1 - a0) for g0, g1 in b.gaps[side])
        # a piece shorter than 1.6 m between two gaps (or a gap and an end) becomes part of the gap: no stubs
        merged, start = [], 0.0
        for g0, g1 in gaps + [(length, length)]:
            if g0 - start < 1.6:
                g0 = min(g0, start)
            merged.append((g0, g1))
            start = max(start, g1)
        gaps = [g for g in merged if g[1] > g[0]]
        dk.bank(b.bm, q0, q1, width=w, height=h, gaps=gaps, seed=11 + i, lod=b.lod)


def shell(b, name, front, door, extra_side=None):
    """Plinth, storeys with their openings (front openings `front` = [(centre, width, bottom, top)], the door
    `door` = (centre, width, height)), corner boards, back and gable windows, roof and gables. Returns (cy, ridge)."""
    body = BODY[name]
    fw, fd = FOOTPRINT[name]
    x0, x1, y0, y1, eave, storeys = -body["hw"], body["hw"], body["y0"], body["y1"], body["eave"], body["storeys"]
    base = BASE[storeys]
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    bm = b.bm
    # forecourt paving, its top in the roof slot (snow levels)
    dk.gbox(bm, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), ("stone", "plain"), step=None,
            over={"+z": ("stone", "shingle", True)}, skip=("-z", "+y"))
    da, dw, dh = door
    gaps = {"front": [(da - dw / 2 - 0.1, da + dw / 2 + 0.1)]}
    for c, w, bot, top in front:
        if bot < base + 0.05:
            gaps["front"].append((c - w / 2 - 0.02, c + w / 2 + 0.02))
    k.plinth_ring(b, x0, x1, y0, y1, 0.0, base, tag=PLINTH[storeys], gaps=gaps)

    wins = []   # (side, pos, a, sill, w, h, shutters)
    if storeys == 2:
        for x in (-W / 2 + 1.6, -0.0, W / 2 - 1.6) if W > 12 else (-W / 2 + 1.5, W / 2 - 1.5):
            wins.append(("back", y1, x, 1.3, 1.0, 1.2, False))
            wins.append(("back", y1, x, 3.9, 0.9, 1.0, True))
        for side, pos in (("left", x0), ("right", x1)):
            for yy in (cy - 1.4, cy + 1.4):
                wins.append((side, pos, yy, 1.3, 1.0, 1.2, False))
            wins.append((side, pos, cy, 3.9, 0.9, 1.0, True))
    else:
        for x in ((-W / 4, W / 4) if W > 7 else (0.0,)):
            wins.append(("back", y1, x, 1.2, 0.9, 1.0, True))
        for side, pos in (("left", x0), ("right", x1)):
            if extra_side and side in extra_side:
                continue
            wins.append((side, pos, cy, 1.2, 0.9, 1.0, True))

    ground = {sd: [] for sd in k.SIDES}
    upper = {sd: [] for sd in k.SIDES}
    for side, pos, a, sl, w, h, _ in wins:
        (ground if sl < FLOOR2 or storeys == 1 else upper)[side].append((a, w, sl, sl + h))
    ground["front"] += list(front) + [(da, dw, base, base + dh)]
    if storeys == 2:
        upper["front"] += [o for o in front if o[2] >= FLOOR2]
        ground["front"] = [o for o in ground["front"] if o[2] < FLOOR2]
        k.storey(b, x0, x1, y0, y1, base, FLOOR2, ground, k.PLASTER)
        k.band(b, x0, x1, y0, y1, FLOOR2 - 0.08)
        k.storey(b, x0, x1, y0, y1, FLOOR2, eave, upper, k.PLANKS)
        k.corners(b, x0, x1, y0, y1, FLOOR2 + 0.08, eave)
    else:
        k.storey(b, x0, x1, y0, y1, base, eave, ground, k.PLANKS)
        k.corners(b, x0, x1, y0, y1, base + 0.07, eave)
    for side, pos, a, sl, w, h, sh in wins:
        k.window(b, side, pos, a, sl, w=w, h=h, shutters=sh)
    # entrance: door with a step, an unlit lantern (dark cab-glass, never `lit`), the mat; no light pool
    k.door(b, "front", y0, da, base, w=dw, h=dh, ground=0.0, canopy=False, lamp=0, number=False, step=True,
           step_tag=("stone", "plain"), pool=False)
    dk.lantern(bm, "front", y0, da + dw / 2 + 0.35, z=base + 1.85, lit=LANTERN, lod=b.lod)
    ridge = k.roof(b, 0.0, cy, W, D, eave, along="x", pitch=PITCH, over_side=OVER_SIDE, over_gable=OVER_GABLE,
                   seed=NAMES.index(name) + 2, banks=False, rafter_step=1.25)
    for side, pos in (("left", x0), ("right", x1)):
        k.gable(b, side, pos, y0, y1, eave, pitch=PITCH, window=(0.7, 0.7) if storeys == 2 else None, sill=0.3,
                centre=cy)
    return cy, ridge


def finish_snow(b, name):
    body = BODY[name]
    k.snow(b, gable_banks=False, bank_sides=())          # rolls only
    banks(b, name, -body["hw"], body["hw"], body["y0"], body["y1"])


def roof_sign(b, name, a, half_w, h, maker):
    """The name board of a one-storey design standing on the front roof slope on two steel posts, its foot clear
    of the Heavy cap: on the wall it would sit under the drooping lip, hidden from the 42 deg game camera."""
    body = BODY[name]
    y_b = body["y0"] + 0.5
    z_r = body["eave"] + k.ROOF_T / math.cos(math.radians(PITCH)) + 0.5 * math.tan(math.radians(PITCH))
    z0 = z_r + 0.55
    for x in (a - half_w * 0.6, a + half_w * 0.6):
        dk.beam(b.bm, (x, y_b + 0.04, z_r - 0.05), (x, y_b + 0.04, z0 + h * 0.7), 0.05, 0.05, STEEL, up=(0, 1, 0))
    maker(b, "front", y_b, a, z0, z0 + h, half_w)


def ski_rental(lod):
    name = SKI_RENTAL
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.5
    y0 = BODY[name]["y0"]
    front = [(-4.65, 3.0, 0.75, 2.75), (4.2, 0.9, 3.9, 4.9)]  # display window (skis and boards), upper window
    door = (-1.7, 1.6, 2.3)
    shell(b, name, front, door)
    display_window(b, "front", y0, -4.65, 3.0, 0.75, 2.75, "skis", seed=0)
    # canopy over the double door
    base = BASE[2]
    zc = base + 2.3 + 0.25
    dk.wbox(b.bm, "front", y0, -2.9, -0.5, zc, zc + 0.12, 0.0, 1.1, DARK, c=0.012, lod=lod, over={"+z": k.SLATE_TOP})
    if b.detail:
        for x in (-2.75, -0.65):
            dk.beam(b.bm, k.P("front", y0, x, zc - 0.6, 0.0), k.P("front", y0, x, zc, 0.85), 0.07, 0.07, DARK)
    b.roll(k.P("front", y0, -2.85, zc + 0.12, 0.55), k.P("front", y0, -0.55, zc + 0.12, 0.55), 1.0, 0.16, lod1=True,
           profile=1)
    dk.icicles(b.bm, k.P("front", y0, -2.9, zc - 0.02, 1.12), k.P("front", y0, -0.5, zc - 0.02, 1.12), seed=4, lod=lod)
    rental_board(b, "front", y0, -1.4, 3.35, 4.25, 2.6)   # under the Heavy lip at the 42 deg game camera
    k.window(b, "front", y0, 4.2, 3.9, w=0.9, h=1.0, shutters=True)  # upper storey right of the board (cut below)
    blade_sign(b, 6.25, y0, 3.35, 4.25, 1.1, RENTAL, True)
    ski_board_rack(b, name, 0.9, 3.6, y0 - 0.55, seed=0)
    ski_board_rack(b, name, 3.9, 6.4, y0 - 0.55, seed=4)
    boot_drying_sign(b, name, "front", y0, 0.2, 1.5)
    prop(b, name, "bench", "left", -6.6, 1.0, d=0.12, length=1.5)
    prop(b, name, "wheelie_bins", "right", 6.6, 3.4, d=0.12)
    finish_snow(b, name)
    return b


def slope_side_rental(lod):
    name = SLOPE_RENTAL
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.2
    y0 = BODY[name]["y0"]
    front = [(-0.6, 2.4, 0.95, 2.1)]                           # counter window
    door = (-3.0, 1.0, 2.15)
    shell(b, name, front, door)
    counter_window(b, "front", y0, -0.6, 2.4, 0.95, 2.1, "skis", seed=1)
    roof_sign(b, name, -0.6, 1.75, 0.62, rental_board)
    blade_sign(b, 3.75, y0, 2.0, 2.85, 0.85, RENTAL, True)
    ski_board_rack(b, name, 1.15, 3.7, y0 - 0.55, seed=2)   # beside the counter
    boot_rack(b, name, "left", -4.0, 1.0)
    prop(b, name, "bench", "right", 4.0, 1.4, d=0.12, length=1.3)
    finish_snow(b, name)
    return b


def sports_shop(lod):
    name = SPORTS_SHOP
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.6
    y0 = BODY[name]["y0"]
    front = [(-3.3, 3.4, 0.7, 2.6), (3.3, 3.4, 0.7, 2.6)]     # two display windows
    door = (0.0, 1.3, 2.3)
    shell(b, name, front, door)
    display_window(b, "front", y0, -3.3, 3.4, 0.7, 2.6, "jackets", seed=0)
    display_window(b, "front", y0, 3.3, 3.4, 0.7, 2.6, "jackets", seed=3)
    awning(b, "front", y0, 0.0, 10.6, 3.05, 1.15, 0.45)
    shop_board(b, "front", y0, 0.0, 3.32, 4.1, 1.9)     # under the Heavy lip at the 42 deg game camera
    blade_sign(b, -5.55, y0, 3.35, 4.15, 1.1, SHOP, False)
    ski_board_rack(b, name, 2.4, 4.4, y0 - 1.3, seed=5)
    a_frame(b, name, -1.6, y0 - 1.0, SHOP)
    prop(b, name, "bench", "left", -5.8, 1.4, d=0.12, length=1.5)
    prop(b, name, "sledge", "right", 5.8, 0.6, d=0.1)
    finish_snow(b, name)
    return b


def slope_side_shop(lod):
    name = SLOPE_SHOP
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.5
    y0 = BODY[name]["y0"]
    front = [(-1.75, 1.8, 0.95, 2.05), (0.65, 1.1, 0.8, 2.05)]  # counter window and small display window
    door = (2.3, 0.95, 2.1)
    shell(b, name, front, door)
    counter_window(b, "front", y0, -1.75, 1.8, 0.95, 2.05, "jackets", seed=2)
    display_window(b, "front", y0, 0.65, 1.1, 0.8, 2.05, "jackets", seed=4)
    awning(b, "front", y0, 1.45, 2.9, 2.68, 0.9, 0.35)
    roof_sign(b, name, -1.0, 1.15, 0.5, shop_board)
    ski_board_rack(b, name, 2.95, 3.9, y0 - 0.55, seed=6)
    a_frame(b, name, 1.2, y0 - 1.2, SHOP, seed=1)
    rubbish_bin(b, name, -3.05, y0 - 0.45)
    finish_snow(b, name)
    return b


MAKERS = {SKI_RENTAL: ski_rental, SLOPE_RENTAL: slope_side_rental, SPORTS_SHOP: sports_shop, SLOPE_SHOP: slope_side_shop}


# --- scene, report, export ----------------------------------------------------------------------------------------


def build_all(bake=True, only=None):
    PROPS.clear()
    col = s.collection(COLLECTION)
    for name in NAMES:
        if only and name != only:
            continue
        root = s.empty(name, col)
        for lod in (0, 1):
            b = MAKERS[name](lod)
            s.turn(b.bm)
            s.finish_part(b.bm, f"{name}_LOD{lod}", root, col, bake=bake, split=True, samples=32)
        root.location = (REVIEW_X[name], 0.0, 0.0)
    s.show(col, 0)
    return col


def report(only=None):
    lines, ok = [], True
    for name in NAMES:
        if only and name != only:
            continue
        root = bpy.data.objects[name]
        objs = {o.name: o for o in root.children if o.type == "MESH"}
        t0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0])
        t1 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 1])
        cap0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0 and "_SnowCap_" in n])
        fw, fd = FOOTPRINT[name]
        budget = BUDGET[name]
        saved = root.location.copy()
        root.location = (0, 0, 0)
        bpy.context.view_layer.update()
        lo, hi = s.bounds([objs[f"{name}_LOD0"], objs[f"{name}_LOD1"]])
        root.location = saved
        bpy.context.view_layer.update()
        fits = max(abs(lo[0]), abs(hi[0])) <= fw / 2 + 1e-3 and max(abs(lo[1]), abs(hi[1])) <= fd / 2 + 0.05
        mats = s.materials(objs.values())
        mats_ok = all(m.startswith("MogulDetail") for m in mats)
        body = BODY[name]
        overhang = max(OVER_SIDE, OVER_GABLE) + 0.07   # gutters
        kinds = sorted({kd for kd, _, _ in PROPS.get(name, [])})
        dists = []
        for kd, x, y in PROPS.get(name, []):
            dx = max(-body["hw"] - x, 0.0, x - body["hw"])
            dy = max(body["y0"] - y, 0.0, y - body["y1"])
            dists.append((kd, math.hypot(dx, dy)))
        near = {kd for kd, d in dists if d <= 1.5}
        good = fits and t0 <= budget and t1 <= LOD1_SHARE * budget and mats_ok and len(near) >= 3
        if name == SKI_RENTAL:
            good &= "boot-drying sign" in near
        ok &= good
        lines.append(
            f"{name:24s} footprint {fw:.0f}x{fd:.0f}  body x {lo[0]:+.2f}..{hi[0]:+.2f} y {lo[1]:+.2f}..{hi[1]:+.2f}"
            f" (exported, front +Y)  {'fits' if fits else 'OUTSIDE'}  roof overhang {overhang:.2f} m  top {hi[2]:.2f} m"
            f"  front door  tris LOD0 {t0} (snow {cap0}) / {budget}  LOD1 {t1} / {int(LOD1_SHARE * budget)}"
            f" ({t1 / budget:.0%})  materials {'+'.join(mats)}  props {', '.join(f'{kd} {d:.2f} m' for kd, d in dists)}"
            f"  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export(name):
    """Exports the empty and its children at the origin, all MogulDetail_* slots merged, with no night light."""
    import build_apartments as ba
    root = bpy.data.objects[name]
    saved = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    kids = [c for c in root.children_recursive if c.type == "MESH"]
    for o in kids:
        o.hide_set(False)
        o.hide_render = False
    bpy.context.view_layer.update()
    slots = [ba.merge_detail_slots(m) for m in kids]
    try:
        return mb.export_fbx(name, EXPORT_FOLDER, dark=True)
    finally:
        for m, sl in zip(kids, slots):
            ba.restore_slots(m, sl)
        root.location = saved


# --- review -------------------------------------------------------------------------------------------------------

NEIGHBOURS = (  # (blend, root object, x, turn): a rescue station and the ski school beside the four, side by side
    (os.path.join(ART, "buildings", "services", "services.blend"), "Service_RescueStation", 32.0, 0.0),
    (os.path.join(ART, "services", "ski-school", "school.blend"), "SkiSchool", 50.0, math.pi),
)


def append_neighbours():
    col = s.collection("RetailReviewNeighbours")
    for path, root_name, x, rot in NEIGHBOURS:
        if not os.path.exists(path):
            continue
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = [n for n in src.objects if n == root_name or n.startswith(root_name + "_")]
        for o in dst.objects:
            if o is None:
                continue
            col.objects.link(o)
            if o.name == root_name:
                o.location = (x, 0.0, 0.0)
                o.rotation_euler = (0.0, 0.0, rot)
            if o.type == "MESH":
                o.hide_render = mb.lod_of(o.name) != 0 or "_SnowCap_" in o.name
    return col


def side_by_side(folder):
    """The four designs, a rescue station and the ski school at the default game camera, 150 m, Moderate look."""
    import review_kit as rk
    scene = bpy.context.scene
    saved = rk._Saved(scene)
    col = append_neighbours()
    try:
        rk._remove_stage()
        sun, cam = rk.build_stage(scene)
        for o in bpy.data.collections[COLLECTION].all_objects:
            if o.type == "MESH":
                o.hide_render = mb.lod_of(o.name) != 0 or "_SnowCap_" in o.name
        for name in NAMES:
            bpy.data.objects[name].rotation_euler = (0, 0, math.pi)
        centre = Vector((10.0, 0.0, 2.0))
        d = 150.0
        eye = rk._orbit(centre, d, rk.game_pitch(d, rk.camera_limits()), 0.0)
        rk._aim(cam, eye, centre, rk.GAME_FOV, rk.GAME_FRAME)
        path = rk._render(os.path.join(folder, "side_by_side_150m.png"))
        eye = rk._orbit(centre, 70.0, rk.game_pitch(70.0, rk.camera_limits()), 0.0)
        rk._aim(cam, eye, centre, rk.GAME_FOV, rk.GAME_FRAME)
        rk._render(os.path.join(folder, "side_by_side_70m.png"))
        return path
    finally:
        rk._remove_stage()
        saved.restore()
        for name in NAMES:
            bpy.data.objects[name].rotation_euler = (0, 0, 0)
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(col)


def review(only=None):
    import review_kit
    out = {}
    for name in NAMES:
        if only and name != only:
            continue
        root = bpy.data.objects[name]
        # The front back to -Y for the review cameras (as the ski school), turned back before the export.
        root.rotation_euler = (0.0, 0.0, math.pi)
        try:
            res = review_kit.review(root, ELEMENT[name], area=os.path.join("buildings", "retail"), model=name,
                                    glow=False)
        finally:
            root.rotation_euler = (0.0, 0.0, 0.0)
        out[name] = {k_: v for k_, v in res.items() if k_ not in ("triangles",)}
        print(res.get("triangles", ""))
    if not only:
        out["side_by_side"] = side_by_side(os.path.join(HERE, "review"))
    return out


def main():
    a = s.args()
    only = a[a.index("--only") + 1] if "--only" in a else None
    s.reset_scene()
    col = build_all(bake="--no-bake" not in a, only=only)
    rep = report(only)
    if not only:
        with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
            f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        print("REVIEW", review(only))
    if "--no-export" not in a and not only:
        print("EXPORTS", [export(n) for n in NAMES])
    if "--no-save" not in a and not only:
        s.show(col, 0)
        s.save(BLEND)


main()
