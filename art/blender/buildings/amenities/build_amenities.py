"""The three guest amenities at the look-and-feel detail level (game-art-detail-amenities-services; amenity-models
spec), built from the shared building parts (`building_parts`, as `k`) on the detail kit like the retail designs
(build_retail.py), with the report, the review set and the FBX export. The layout (BODY, FOOTPRINT, NAMES, entrances,
object names) is the one of assets-amenity-models; walls, windows, doors, roof, snow and props come from the shared
kit, the amenity parts (ticket windows, queue lanes, ticket machine, locker wall, wash basin, signs) are built here
from kit primitives. The helpers in the first part are shared with build_services.py.

Headless (regenerates amenities.blend, report.txt, the review set and the three FBX files):
    blender -b --factory-startup --python art/blender/buildings/amenities/build_amenities.py
        [-- --no-export --no-bake --no-save --review --only <Name>]

Frame (Blender) while building: X = width, Y = depth with the FRONT (forecourt, entrance) at -Y, Z up, pivot at the
footprint centre on the floor. The finished bmesh is turned 180 deg about Z before `mb.finish`, so the forecourt
faces Unity +Z.

Each building is an empty "Amenity_<Kind>" with four children:
    Amenity_<Kind>_LOD0 / _LOD1              body (MogulDetail_* + MogulDetailRoof, roof slot first)
    Amenity_<Kind>_SnowCap_LOD0 / _LOD1      Heavy snow (roof cap, rolls, icicles and on LOD0 the banks), mb.split_snow
The distant level is the impostor baked in Unity (AmenityPrefabBuilder).

Designs (AmenityCatalogue.cs; footprint width x depth, forecourt included):
- Lift pass office 10 x 8: plank kiosk on a roughcast plinth; two ticket windows with a counter ledge and a warm
  interior (daytime swatch, never lit) and a staff door under one canopy with an unlit pendant lamp; the blue PASS
  board with a white pass card standing on the canopy, a blue blade sign, a price board, two queue lanes, a ticket
  machine; props: bench, ski rack, rubbish bin.
- Locker room 8 x 6: plank building whose front is a wide glazing with rows of coloured locker doors 0.5 m behind
  the glass, a glass door, a blue boot-heater sign, the green key board on the front slope; props: bench, boot rack,
  ski rack.
- Toilet block 6 x 4: light painted panels on a roughcast plinth, two entrances with teal pictogram plates (one door
  standing open on a wash basin and mirror), small high gable windows, a steel ventilation chimney and a teal board
  with both pictograms on the front slope; props: ski rack, rubbish bin, bench.

Amenities never light (building-night-lights): every glass and lamp face carries window seed 0
(`mb.export_fbx(dark=True)`), no `lit` kind is used and no light pool is drawn. The marks are modelled palette
geometry (design Decision 9: the sign atlas has no free cells).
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

COLLECTION = "Amenities"
BLEND = os.path.join(HERE, "amenities.blend")
EXPORT_FOLDER = os.path.join("Buildings", "Amenities")
PASS_OFFICE, LOCKERS, TOILETS = "Amenity_PassOffice", "Amenity_Lockers", "Amenity_Toilets"
NAMES = (PASS_OFFICE, LOCKERS, TOILETS)
FOOTPRINT = {PASS_OFFICE: (10.0, 8.0), LOCKERS: (8.0, 6.0), TOILETS: (6.0, 4.0)}
BUDGET = {n: mb.lod_budget("amenity", 0) for n in NAMES}     # 6,000 LOD0 incl. Heavy snow
LOD1_SHARE = 0.3
REVIEW_X = {PASS_OFFICE: -14.0, LOCKERS: -2.0, TOILETS: 8.0}

# Body (walls): x half width, front wall y0, back wall y1, eave height.
BODY = {
    PASS_OFFICE: dict(hw=3.8, y0=-1.4, y1=3.2, eave=4.3),
    LOCKERS: dict(hw=3.3, y0=-1.4, y1=2.15, eave=3.65),
    TOILETS: dict(hw=2.5, y0=-1.0, y1=1.15, eave=2.8),
}
OVER_SIDE, OVER_GABLE, PITCH = 0.45, 0.45, 25.0
BASE = 0.5                          # plinth top = door threshold

WHITE = ("snow", "plain")
DARK = k.DARK
DARK_TOP = k.DARK_TOP
STEEL = k.STEEL
GLASS = ("glass", "glass")
LAMP_GLASS = ("cab-glass", "plain")        # unlit lamp glass: dark, never `lit`, not window glass
PASS_BLUE, KEY_GREEN, TEAL = ("rental-blue", "plain"), ("cabin-green", "plain"), ("turquoise", "plain")
WARM = ("lit-warm", "plain")               # the ticket office interior: a daytime colour, never a night part
WALL = {PASS_OFFICE: k.PLANKS, LOCKERS: k.PLANKS, TOILETS: ("timber-light", "planks_v")}
LOCKER_COLOURS = ("signal-red", "lemon", "turquoise", "rental-blue", "lime", "lift-orange", "pink")
PROPS = {}                          # name -> [(kind, x, y)] on LOD0, for the report


def record(b, name, kind, x, y):
    if b.detail:
        PROPS.setdefault(name, []).append((kind, x, y))


# --- lettering, boards, marks (shared with build_services.py) ------------------------------------------------------

GLYPHS = dict(s.GLYPHS)
GLYPHS.update({
    "R": [(0, 0, 1, 5), (1, 4, 2, 5), (2, 3, 3, 4), (1, 2, 2, 3), (2, 0, 3, 2)],
    "E": [(0, 0, 1, 5), (1, 4, 3, 5), (1, 2, 2.5, 3), (1, 0, 3, 1)],
    "A": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 4, 2, 5), (1, 2, 2, 3)],
    "P": [(0, 0, 1, 5), (1, 4, 3, 5), (2, 2, 3, 4), (1, 2, 2, 3)],
    "G": [(0, 0, 1, 5), (1, 4, 3, 5), (1, 0, 3, 1), (2, 1, 3, 2.5), (1.5, 2, 3, 2.5)],
    "U": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 0, 2, 1)],
    "T": [(0, 4, 3, 5), (1, 0, 2, 4)],
    "N": [(0, 0, 1, 5), (1, 4, 2, 5), (2, 0, 3, 4)],
    "M": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 3, 2, 5)],
    "D": [(0, 0, 1, 5), (1, 4, 2.5, 5), (2, 1, 3, 4), (1, 0, 2.5, 1)],
})


def lettering(bm, side, pos, text, a, z0, unit, d0, d1, tag=WHITE):
    adv = 4 * unit
    x = a - (len(text) * adv - unit) / 2
    for ch in text:
        for a0, b0, a1, b1 in GLYPHS.get(ch, []):
            dk.wbox(bm, side, pos, x + a0 * unit, x + a1 * unit, z0 + b0 * unit, z0 + b1 * unit, d0, d1, tag)
        x += adv


def wall_bar(bm, side, pos, a, z, length, width, angle, d0, d1, tag):
    """A flat bar on a wall turned `angle` degrees in the wall plane (crosses, petals, lanyards)."""
    al, out = dk.along_vec(side), dk.OUT[side]
    c, sn = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    ex = al * c + Vector((0, 0, 1)) * sn
    ey = -al * sn + Vector((0, 0, 1)) * c
    centre = dk.wall_point(side, pos, a, z, (d0 + d1) / 2)
    return dk._obox(bm, centre, (ex, ey, out), (length / 2, width / 2, (d1 - d0) / 2), tag)


def board(b, side, pos, a, z0, z1, half_w, tag, frame=WHITE, d=0.07, roll=True):
    """A bevelled sign board (1 cm bevel) on the wall with a 4 cm frame; its top takes a snow roll."""
    bm = b.bm
    dk.wbox(bm, side, pos, a - half_w, a + half_w, z0, z1, 0.0, d, tag, c=0.01, lod=b.lod)
    if b.detail and frame is not None:
        for l, r, lo, hi in ((a - half_w, a + half_w, z0, z0 + 0.04), (a - half_w, a + half_w, z1 - 0.04, z1),
                             (a - half_w, a - half_w + 0.04, z0, z1), (a + half_w - 0.04, a + half_w, z0, z1)):
            dk.wbox(bm, side, pos, l, r, lo, hi, d, d + 0.015, frame)
    if roll:
        b.roll(k.P(side, pos, a - half_w + 0.05, z1, d / 2), k.P(side, pos, a + half_w - 0.05, z1, d / 2), 0.1, 0.09)


def mark(b, side, pos, a0, a1, z0, z1, d=0.085, tag=WHITE):
    dk.wbox(b.bm, side, pos, a0, a1, z0, z1, d, d + 0.015, tag)


def person(b, side, pos, a, z0, h, skirt, d=0.085, tag=WHITE):
    """A toilet pictogram: head, body and legs; the skirt one has a stepped dress."""
    hd = 0.17 * h
    mark(b, side, pos, a - hd / 2, a + hd / 2, z0 + h - hd, z0 + h, d, tag)
    if skirt:
        mark(b, side, pos, a - 0.11 * h, a + 0.11 * h, z0 + 0.55 * h, z0 + 0.79 * h, d, tag)
        mark(b, side, pos, a - 0.2 * h, a + 0.2 * h, z0 + 0.3 * h, z0 + 0.56 * h, d, tag)
        for sg in (-1, 1):
            mark(b, side, pos, a + sg * 0.07 * h - 0.03 * h, a + sg * 0.07 * h + 0.03 * h, z0, z0 + 0.3 * h, d, tag)
    else:
        mark(b, side, pos, a - 0.13 * h, a + 0.13 * h, z0 + 0.4 * h, z0 + 0.79 * h, d, tag)
        for sg in (-1, 1):
            mark(b, side, pos, a + sg * 0.065 * h - 0.04 * h, a + sg * 0.065 * h + 0.04 * h, z0, z0 + 0.4 * h, d, tag)


def roof_board(b, body, a, half_w, h, tag, maker):
    """A name board standing on the front roof slope on two steel posts, its foot clear of the Heavy cap: on the wall
    it would sit under the drooping lip, hidden from the 42 deg game camera (as the retail slope-side boards).
    `maker(b, side, pos, z0, z1)` draws the marks on its face."""
    y_b = body["y0"] + 0.5
    z_r = body["eave"] + k.ROOF_T / math.cos(math.radians(PITCH)) + 0.5 * math.tan(math.radians(PITCH))
    z0 = z_r + 0.55
    for x in (a - half_w * 0.6, a + half_w * 0.6):
        dk.beam(b.bm, (x, y_b + 0.04, z_r - 0.05), (x, y_b + 0.04, z0 + h * 0.7), 0.05, 0.05, STEEL, up=(0, 1, 0))
    board(b, "front", y_b, a, z0, z0 + h, half_w, tag)
    maker(b, "front", y_b, z0, z0 + h)


def _quad(bm, side, pos, pts, tag, out):
    return dk._poly(bm, [k.P(side, pos, a, z, d) for a, z, d in pts], tag, out)


def opening_box(b, side, pos, l, r, z0, z1, depth, back, sides):
    """The room behind an opening, from the end of the 18 cm reveal to `depth` behind the wall face: a back wall
    facing out and the two cheeks, floor and ceiling facing in (nothing is seen through the building)."""
    bm, al, out, up = b.bm, dk.along_vec(side), dk.OUT[side], k.UP
    r0, r1 = -dk.REVEAL, -depth
    _quad(bm, side, pos, [(l, z0, r1), (r, z0, r1), (r, z1, r1), (l, z1, r1)], back, out)
    _quad(bm, side, pos, [(l, z0, r0), (l, z1, r0), (l, z1, r1), (l, z0, r1)], sides, al)
    _quad(bm, side, pos, [(r, z0, r0), (r, z1, r0), (r, z1, r1), (r, z0, r1)], sides, -al)
    _quad(bm, side, pos, [(l, z0, r0), (r, z0, r0), (r, z0, r1), (l, z0, r1)], sides, up)
    _quad(bm, side, pos, [(l, z1, r0), (r, z1, r0), (r, z1, r1), (l, z1, r1)], sides, -up)


def glazing(b, side, pos, l, r, z0, z1, mullion=1.2, frame=DARK):
    """Clear shop glazing in an opening: glass 11 cm behind the face as a transom light and one glint strip per
    light (the detail shader's glass is opaque; a full pane would hide what stands behind it, as retail), frame,
    mullions about every `mullion` m, side and head trim. LOD1: one glass pane."""
    bm, out, gd = b.bm, dk.OUT[side], -0.11
    if not b.detail:
        _quad(bm, side, pos, [(l, z0, gd), (r, z0, gd), (r, z1, gd), (l, z1, gd)], GLASS, out)
        return
    zt = z1 - 0.4
    _quad(bm, side, pos, [(l, zt, gd), (r, zt, gd), (r, z1, gd), (l, z1, gd)], GLASS, out)
    n = max(1, round((r - l) / mullion))
    for i in range(n):
        l0, r0 = l + (r - l) * i / n, l + (r - l) * (i + 1) / n
        sw = r0 - l0
        _quad(bm, side, pos, [(l0 + sw * 0.2, z0 + 0.05, gd), (l0 + sw * 0.25, z0 + 0.05, gd),
                              (l0 + sw * 0.65, zt - 0.05, gd), (l0 + sw * 0.6, zt - 0.05, gd)], GLASS, out)
    fw = 0.07
    dk.wbox(bm, side, pos, l, l + fw, z0, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, r - fw, r, z0, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, z1 - fw, z1, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, z0, z0 + fw, -0.13, -0.04, frame)
    dk.wbox(bm, side, pos, l + fw, r - fw, zt - 0.03, zt + 0.03, -0.12, -0.06, frame)
    for i in range(1, n):
        m = l + (r - l) * i / n
        dk.wbox(bm, side, pos, m - 0.035, m + 0.035, z0 + fw, zt, -0.12, -0.06, frame)
    dk.wbox(bm, side, pos, l - 0.1, l, z0, z1, 0.0, 0.03, frame)
    dk.wbox(bm, side, pos, r, r + 0.1, z0, z1, 0.0, 0.03, frame)
    dk.wbox(bm, side, pos, l - 0.12, r + 0.12, z1, z1 + 0.14, 0.0, 0.05, frame)


def sill(b, side, pos, l, r, z, d1=0.09, tag=DARK, roll=True):
    dk.wbox(b.bm, side, pos, l - 0.12, r + 0.12, z - 0.07, z, -0.11, d1, tag, c=0.012, lod=b.lod)
    _quad(b.bm, side, pos, [(l - 0.12, z + 0.003, -0.04), (r + 0.12, z + 0.003, -0.04), (r + 0.12, z + 0.003, d1),
                            (l - 0.12, z + 0.003, d1)], tag[:2] + (True,), k.UP)
    if roll:
        b.roll(k.P(side, pos, l - 0.12, z, 0.0), k.P(side, pos, r + 0.12, z, 0.0), 0.16, 0.09)


def canopy(b, side, pos, l, r, z, depth, posts=(), icicle_seed=0):
    """A flat canopy (12 cm slab with a 14 cm fascia, its top in the roof slot) `depth` m out from the wall at `z`,
    optionally on posts at the given positions along the wall; a snow roll along its top and icicles under its edge."""
    bm = b.bm
    dk.wbox(bm, side, pos, l, r, z, z + 0.12, 0.0, depth, DARK, c=0.012, lod=b.lod, over={"+z": k.SLATE_TOP})
    if b.detail:
        dk.wbox(bm, side, pos, l, r, z - 0.06, z, depth - 0.08, depth, DARK)
    for a in posts:
        dk.cbox(bm, k.P(side, pos, a - 0.08, 0.0, depth - 0.2), k.P(side, pos, a + 0.08, z, depth - 0.04), DARK,
                c=0.012, lod=b.lod)
    if not posts and b.detail:
        for a in (l + 0.15, r - 0.15):
            dk.beam(bm, k.P(side, pos, a, z - 0.6, 0.0), k.P(side, pos, a, z, depth * 0.8), 0.07, 0.07, DARK)
    b.roll(k.P(side, pos, l + 0.08, z + 0.12, depth * 0.5), k.P(side, pos, r - 0.08, z + 0.12, depth * 0.5),
           depth * 0.9, 0.16, lod1=True, profile=1)
    dk.icicles(bm, k.P(side, pos, l, z - 0.06, depth + 0.02), k.P(side, pos, r, z - 0.06, depth + 0.02),
               seed=icicle_seed, lod=b.lod)


def pendant_lamp(b, side, pos, a, z, d):
    """An unlit lamp hanging under a canopy: a graphite shade over a dark cab-glass bowl (never lit, no pool)."""
    if not b.detail:
        return
    p = k.P(side, pos, a, z, d)
    dk.tube(b.bm, [p, p - k.UP * 0.25], 0.012, ("graphite", "metal"), sides=4)
    dk.tube(b.bm, [p - k.UP * 0.25, p - k.UP * 0.37], 0.16, ("graphite", "metal"), sides=8)
    dk.tube(b.bm, [p - k.UP * 0.37, p - k.UP * 0.43], 0.1, LAMP_GLASS, sides=8)


def rubbish_bin(b, name, x, y):
    """A round bin on a post with a lid (LOD0)."""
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


def banks(b, footprint, x0, x1, y0, y1, height=0.4, min_room=0.81):
    """Heavy banks along the four walls inside the footprint where it can, leaving the recorded gaps (doors, openings,
    racks; pieces shorter than 1.6 m between gaps join the gap); into the body bmesh (snow faces: split into the cap).
    LOD0 only."""
    if not b.detail:
        return
    fw, fd = footprint
    lines = {}
    for side, wall, edge in (("front", y0, -fd / 2), ("back", y1, fd / 2), ("left", x0, -fw / 2), ("right", x1, fw / 2)):
        room = abs(edge - wall)
        if room < min_room:     # too close to the footprint edge (a gable side): no bank there
            continue
        sg = 1 if edge > wall else -1
        off = max(0.35, min(0.8, room * 0.45))
        c = wall + sg * off
        width = max(0.45, min(1.2, (room - off) / 0.85))      # the skirt (0.83 x width) stays in the footprint
        if side in ("front", "back"):
            q0, q1 = Vector((x0 - 0.5, c, 0)), Vector((x1 + 0.5, c, 0))
        else:
            q0, q1 = Vector((c, y0 - 0.5, 0)), Vector((c, y1 + 0.5, 0))
        lines[side] = (q0, q1, width, height)
    for i, side in enumerate(k.SIDES):
        if side not in lines:
            continue
        q0, q1, w, h = lines[side]
        a0 = q0.x if side in ("front", "back") else q0.y
        length = (q1 - q0).length
        gaps = sorted((g0 - a0, g1 - a0) for g0, g1 in b.gaps[side])
        merged, start = [], 0.0
        for g0, g1 in gaps + [(length, length)]:
            if g0 - start < 1.6:
                g0 = min(g0, start)
            merged.append((g0, g1))
            start = max(start, g1)
        gaps = [g for g in merged if g[1] > g[0]]
        dk.bank(b.bm, q0, q1, width=w, height=h, gaps=gaps, seed=11 + i, lod=b.lod)


# --- amenity parts ------------------------------------------------------------------------------------------------


def shell(b, name, front, doors, windows):
    """Forecourt, plinth, walls with their openings (`front` = [(centre, width, bottom, top)] cut in the front wall,
    `doors` = [(centre, width, height)], `windows` = [(side, a, sill, w, h, shutters)]), corner boards, the kit roof
    with gutters and downpipes and the gables. Returns (cy, ridge)."""
    body = BODY[name]
    fw, fd = FOOTPRINT[name]
    x0, x1, y0, y1, eave = -body["hw"], body["hw"], body["y0"], body["y1"], body["eave"]
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    bm = b.bm
    dk.gbox(bm, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), ("stone", "plain"), step=None,
            over={"+z": ("stone", "shingle", True)}, skip=("-z", "+y"))
    gaps = {"front": [(c - w / 2 - 0.1, c + w / 2 + 0.1) for c, w, _ in doors]}
    k.plinth_ring(b, x0, x1, y0, y1, 0.0, BASE, tag=k.ROUGHCAST, gaps=gaps)
    pos = {"front": y0, "back": y1, "left": x0, "right": x1}
    openings = {sd: [] for sd in k.SIDES}
    openings["front"] += list(front) + [(c, w, BASE, BASE + h) for c, w, h in doors]
    for side, a, sl, w, h, _ in windows:
        openings[side].append((a, w, sl, sl + h))
    k.storey(b, x0, x1, y0, y1, BASE, eave, openings, WALL[name])
    k.corners(b, x0, x1, y0, y1, BASE + 0.07, eave)
    for side, a, sl, w, h, sh in windows:
        k.window(b, side, pos[side], a, sl, w=w, h=h, shutters=sh)
    ridge = k.roof(b, 0.0, cy, W, D, eave, along="x", pitch=PITCH, over_side=OVER_SIDE, over_gable=OVER_GABLE,
                   seed=NAMES.index(name) + 3, banks=False, rafter_step=1.6)
    for side, p in (("left", x0), ("right", x1)):
        k.gable(b, side, p, y0, y1, eave, pitch=PITCH, window=None, centre=cy, tag=WALL[name])
    return cy, ridge


def finish_snow_lines(b, footprint, x0, x1, y0, y1, min_room=0.81):
    """The recorded rolls and the Heavy banks round the walls x0..x1, y0..y1 (both into the body: split into the cap);
    no bank on a side with less than `min_room` m between the wall and the footprint edge."""
    k.snow(b, gable_banks=False, bank_sides=())          # rolls only
    banks(b, footprint, x0, x1, y0, y1, min_room=min_room)


def finish_snow(b, name):
    body = BODY[name]
    finish_snow_lines(b, FOOTPRINT[name], -body["hw"], body["hw"], body["y0"], body["y1"])


def ticket_window(b, y0, a, w=1.5, z0=1.05, z1=2.15):
    """A ticket window in an opening `shell` cut: a warm interior 0.55 m behind the face (daytime colour, never lit),
    a 40 cm counter ledge on two brackets with a roll of snow, a speaking glass over the upper half (opaque detail
    glass) with a dark frame and a sliding-hatch bar; LOD1 the warm box and the ledge."""
    bm, l, r = b.bm, a - w / 2, a + w / 2
    opening_box(b, "front", y0, l, r, z0, z1, 0.55, WARM, ("plaster", "plain"))
    dk.wbox(bm, "front", y0, l - 0.15, r + 0.15, z0 - 0.06, z0, -0.25, 0.4, ("timber", "planks_h"), c=0.01, lod=b.lod,
            over={"+z": ("timber", "planks_h", True)})
    b.roll(k.P("front", y0, l - 0.08, z0, 0.22), k.P("front", y0, r + 0.08, z0, 0.22), 0.3, 0.08, lod1=True, profile=1)
    if not b.detail:
        return
    zg = z0 + 0.45
    _quad(bm, "front", y0, [(l, zg, -0.11), (r, zg, -0.11), (r, z1, -0.11), (l, z1, -0.11)], GLASS, dk.OUT["front"])
    dk.wbox(bm, "front", y0, l, r, zg - 0.04, zg, -0.13, -0.05, DARK)                 # hatch bar
    dk.wbox(bm, "front", y0, a - 0.03, a + 0.03, zg, z1, -0.12, -0.07, DARK)          # mullion
    for x in (l + 0.15, r - 0.15):
        dk.beam(bm, k.P("front", y0, x, z0 - 0.45, 0.0), k.P("front", y0, x, z0 - 0.06, 0.34), 0.05, 0.05, DARK)
    dk.wbox(bm, "front", y0, l - 0.1, l, z0, z1, 0.0, 0.03, DARK)
    dk.wbox(bm, "front", y0, r, r + 0.1, z0, z1, 0.0, 0.03, DARK)
    dk.wbox(bm, "front", y0, l - 0.12, r + 0.12, z1, z1 + 0.14, 0.0, 0.05, DARK)
    # the clerk's desk inside: a counter top and a dark screen
    dk.wbox(bm, "front", y0, l + 0.05, r - 0.05, z0 - 0.02, z0 + 0.04, -0.55, -0.3, ("timber-light", "plain"))
    dk.wbox(bm, "front", y0, a + 0.15, a + 0.5, z0 + 0.04, z0 + 0.34, -0.5, -0.46, ("graphite", "plain"))


def price_board(b, y0, a, z0, z1, half_w):
    """A graphite price board in a timber frame: white rows of text bars with lift-yellow prices, a blue head band."""
    board(b, "front", y0, a, z0, z1, half_w, ("graphite", "plain"), frame=("timber", "plain"))
    mark(b, "front", y0, a - half_w + 0.06, a + half_w - 0.06, z1 - 0.18, z1 - 0.06, tag=PASS_BLUE)
    if not b.detail:
        return
    rows = 3
    for i in range(rows):
        z = z1 - 0.3 - i * (z1 - z0 - 0.4) / rows
        mark(b, "front", y0, a - half_w + 0.1, a + 0.05, z - 0.04, z, tag=WHITE)
        mark(b, "front", y0, a + half_w - 0.3, a + half_w - 0.1, z - 0.05, z + 0.01, tag=("lift-yellow", "plain"))


def pass_card(b, side, pos, a, zc, h, d=0.085):
    """The white lift-pass card: a card with clipped corners, a blue punch hole and stripe, a white lanyard above."""
    cw, ch = 0.95 * h, 0.6 * h
    z0 = zc - ch * 0.62
    mark(b, side, pos, a - cw / 2, a + cw / 2, z0 + 0.04, z0 + ch - 0.04, d)
    mark(b, side, pos, a - cw / 2 + 0.04, a + cw / 2 - 0.04, z0, z0 + ch, d)
    mark(b, side, pos, a - 0.06 * h, a + 0.06 * h, z0 + ch - 0.2 * h, z0 + ch - 0.09 * h, d + 0.012, PASS_BLUE)
    mark(b, side, pos, a - cw * 0.38, a + cw * 0.38, z0 + 0.1 * h, z0 + 0.17 * h, d + 0.012, PASS_BLUE)



def pass_board(b, y_face, a, z0, z1, half_w):
    """The blue PASS board standing on the canopy's front edge: the white card at the left, PASS in block letters."""
    board(b, "front", y_face, a, z0, z1, half_w, PASS_BLUE)
    h = z1 - z0
    pass_card(b, "front", y_face, a - half_w + h * 0.7, (z0 + z1) / 2, h)
    unit = min(h * 0.55 / 5, (2 * half_w - h * 1.5) / (4 * 4))
    if b.detail:
        lettering(b.bm, "front", y_face, "PASS", a + h * 0.55, (z0 + z1) / 2 - 2.5 * unit, unit, 0.085, 0.1)
    else:
        mark(b, "front", y_face, a + h * 0.55 - 7.5 * unit, a + h * 0.55 + 7.5 * unit, (z0 + z1) / 2 - 1.5 * unit,
             (z0 + z1) / 2 + 1.5 * unit)


def blade_sign(b, x, y0, z0, z1, depth, tag, emblem):
    """A bevelled board standing out from the front wall on a steel bracket, `emblem(side, pos, a, zc, h)` on both
    faces."""
    bm = b.bm
    dk.beam(bm, (x, y0, z1 + 0.09), (x, y0 - depth - 0.12, z1 + 0.09), 0.04, 0.04, STEEL)
    if b.detail:
        dk.beam(bm, (x, y0, z1 - 0.35), (x, y0 - 0.45, z1 + 0.09), 0.03, 0.03, STEEL)
    y_a, y_b = y0 - 0.22, y0 - depth
    dk.cbox(bm, (x - 0.05, y_b, z0), (x + 0.05, y_a, z1), tag, c=0.01, lod=b.lod)
    for side, pos in (("left", x - 0.05), ("right", x + 0.05)):
        emblem(side, pos, (y_a + y_b) / 2, (z0 + z1) / 2, z1 - z0)
    b.roll((x, y_a - 0.03, z1), (x, y_b + 0.03, z1), 0.1, 0.08)


def queue_lanes(b, xs, y_near, y_far):
    """Queue barrier lanes: steel posts at both ends and the middle of each divider with a blue belt between them."""
    bm = b.bm
    for x in xs:
        for y in (y_near, y_far):
            dk.tube(bm, [(x, y, 0.0), (x, y, 0.95)], 0.035, STEEL, sides=6 if b.detail else 4)

        dk.cbox(bm, (x - 0.01, y_far, 0.84), (x + 0.01, y_near, 0.9), ("rental-blue", "fabric"), c=0)
        b.roll((x, y_far + 0.05, 0.95), (x, y_near - 0.05, 0.95), 0.06, 0.04)
    b.gap("front", min(xs) - 0.2, max(xs) + 0.2)


def ticket_machine(b, name, x, y):
    """A blue ticket machine (0.6 x 0.45 x 1.65 m) with a dark screen, a card slot and a little roof (LOD0)."""
    if not b.detail:
        return
    bm = b.bm
    dk.cbox(bm, (x - 0.3, y - 0.22, 0.0), (x + 0.3, y + 0.22, 1.6), ("rental-blue", "metal"), c=0.03)
    dk.cbox(bm, (x - 0.36, y - 0.3, 1.6), (x + 0.36, y + 0.28, 1.68), ("graphite", "metal"), c=0.01,
            over={"+z": ("graphite", "metal", True)})
    dk.cbox(bm, (x - 0.2, y - 0.235, 1.05), (x + 0.2, y - 0.2, 1.4), ("cab-glass", "plain"), c=0)
    dk.cbox(bm, (x - 0.12, y - 0.24, 0.85), (x + 0.12, y - 0.2, 0.9), ("graphite", "plain"), c=0)
    dk.cbox(bm, (x - 0.25, y - 0.25, 1.5), (x + 0.25, y - 0.2, 1.57), WHITE, c=0)
    b.roll((x - 0.3, y, 1.68), (x + 0.3, y, 1.68), 0.5, 0.1)
    record(b, name, "ticket machine", x, y)


# --- designs ------------------------------------------------------------------------------------------------------


def pass_office(lod):
    name = PASS_OFFICE
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.2
    body = BODY[name]
    y0, x1 = body["y0"], body["hw"]
    wins = [("front", x, 1.05, 1.5, 1.1) for x in (-2.0, 2.0)]
    front = [(x, w, z0, z0 + h) for _, x, z0, w, h in wins]
    windows = [("back", -1.9, 1.3, 1.0, 1.1, False), ("back", 1.9, 1.3, 1.0, 1.1, False)]
    shell(b, name, front, [(0.0, 0.9, 2.0)], windows)
    for x in (-2.0, 2.0):
        ticket_window(b, y0, x)
    k.door(b, "front", y0, 0.0, BASE, w=0.9, h=2.0, ground=0.0, canopy=False, lamp=0, number=False, step=True,
           step_tag=("stone", "plain"), pool=False)
    # one canopy over both windows and the door, posts at its outer corners, an unlit pendant lamp over the door
    depth, zc = 1.2, 2.9
    canopy(b, "front", y0, -3.95, 3.95, zc, depth, posts=(-3.8, 3.8), icicle_seed=5)
    pendant_lamp(b, "front", y0, 0.0, zc, 0.6)
    # the blue PASS board standing on the canopy's front edge on two posts
    y_face = y0 - depth + 0.12
    zb = zc + 0.18
    for x in (-1.6, 1.6):
        dk.beam(b.bm, (x, y_face + 0.05, zc + 0.12), (x, y_face + 0.05, zb + 0.4), 0.05, 0.05, STEEL, up=(0, 1, 0))
    pass_board(b, y_face, 0.0, zb, zb + 0.7, 2.2)
    _side_blade(b, x1, y0 + 0.6, 2.0, 2.7)
    price_board(b, y0, 3.3, 0.95, 1.8, 0.36)
    queue_lanes(b, (-3.1, -0.9, 0.9, 3.1) if b.detail else (-3.1, 3.1), y0 - depth - 0.25, -3.75)
    ticket_machine(b, name, -4.45, y0 - 0.5)
    prop(b, name, "bench", "left", -body["hw"], 2.2, d=0.12, length=1.4)
    prop(b, name, "ski_rack", "right", x1, 1.6, d=0.1, pairs=2, pole_pairs=1)
    rubbish_bin(b, name, 4.45, y0 - 0.5)
    b.gap("front", -4.0, 4.0)
    finish_snow(b, name)
    return b


def _side_blade(b, x1, y, z0, z1):
    """The blue blade sign on the right corner, standing out from the right gable wall with the pass card."""
    bm = b.bm
    depth = 0.75
    dk.beam(bm, (x1, y, z1 + 0.09), (x1 + depth + 0.12, y, z1 + 0.09), 0.04, 0.04, STEEL)
    if b.detail:
        dk.beam(bm, (x1, y, z1 - 0.35), (x1 + 0.45, y, z1 + 0.09), 0.03, 0.03, STEEL)
    xa, xb = x1 + 0.2, x1 + depth
    dk.cbox(bm, (xa, y - 0.05, z0), (xb, y + 0.05, z1), PASS_BLUE, c=0.01, lod=b.lod)
    for side, pos in (("front", y - 0.05), ("back", y + 0.05)):
        pass_card(b, side, pos, (xa + xb) / 2, (z0 + z1) / 2 + 0.05, (z1 - z0) * 0.75, d=0.0)
    b.roll((xa + 0.03, y, z1), (xb - 0.03, y, z1), 0.1, 0.08)


def boot_heater_sign(b, name, side, pos, a, z):
    """A small blue board with a white boot and three heat waves (the boot heaters inside)."""
    bm = b.bm
    dk.wbox(bm, side, pos, a - 0.3, a + 0.3, z, z + 0.5, 0.0, 0.04, PASS_BLUE, c=0.008, lod=b.lod)
    mark(b, side, pos, a - 0.18, a - 0.06, z + 0.1, z + 0.36, 0.04)
    mark(b, side, pos, a - 0.18, a + 0.04, z + 0.1, z + 0.18, 0.04)
    if b.detail:
        for i in range(3):
            aa = a + 0.08 + i * 0.07
            mark(b, side, pos, aa, aa + 0.03, z + 0.22, z + 0.42, 0.04, ("lift-orange", "plain"))
    record(b, name, "boot-heater sign", *k.P(side, pos, a, 0.0, 0.1).xy)


def key_marks(b, side, pos, z0, z1, a=0.0, half_w=1.5):
    """The white key at the left of the green board and LOCKERS in block letters."""
    h = z1 - z0
    zc = (z0 + z1) / 2
    rx = a - half_w + h * 0.45
    r, t = 0.27 * h, 0.08 * h
    mark(b, side, pos, rx - r, rx + r, zc + r - t, zc + r)
    mark(b, side, pos, rx - r, rx + r, zc - r, zc - r + t)
    mark(b, side, pos, rx - r, rx - r + t, zc - r, zc + r)
    mark(b, side, pos, rx + r - t, rx + r, zc - r, zc + r)
    mark(b, side, pos, rx + r, rx + r + 0.7 * h, zc - t / 2, zc + t / 2)
    mark(b, side, pos, rx + r + 0.5 * h, rx + r + 0.7 * h, zc - 0.25 * h, zc)
    if b.detail:
        mark(b, side, pos, rx + r + 0.25 * h, rx + r + 0.37 * h, zc - 0.18 * h, zc)
    unit = min(h * 0.5 / 5, (2 * half_w - h * 1.6) / (7 * 4))
    x = a + h * 0.55
    if b.detail:
        lettering(b.bm, side, pos, "LOCKERS", x, zc - 2.5 * unit, unit, 0.085, 0.1)
    else:
        mark(b, side, pos, x - 13.5 * unit, x + 13.5 * unit, zc - 1.5 * unit, zc + 1.5 * unit)


def locker_wall(b, y0, l, r, z0, z1, depth):
    """Rows of coloured locker doors on the back of the glazing's room, `depth` behind the wall face, each with a
    steel handle and a number plate; LOD1 one coloured band per row."""
    rows, rh = 3, (z1 - z0 - 0.1) / 3
    back = -depth + 0.005
    for i in range(rows):
        rz0 = z0 + 0.05 + i * rh
        if b.detail:
            cols = int((r - l) / 0.44)
            cw = (r - l) / cols
            for c in range(cols):
                a = l + (c + 0.5) * cw
                col = (LOCKER_COLOURS[(c + 2 * i) % len(LOCKER_COLOURS)], "metal")
                dk.wbox(b.bm, "front", y0, a - cw / 2 + 0.025, a + cw / 2 - 0.025, rz0 + 0.03, rz0 + rh - 0.03, back,
                        back + 0.02, col)
                dk.wbox(b.bm, "front", y0, a + cw * 0.25, a + cw * 0.32, rz0 + rh * 0.4, rz0 + rh * 0.62, back + 0.02,
                        back + 0.04, STEEL)
        else:
            col = (LOCKER_COLOURS[(3 * i) % len(LOCKER_COLOURS)], "metal")
            dk.wbox(b.bm, "front", y0, l + 0.05, r - 0.05, rz0 + 0.03, rz0 + rh - 0.03, back, back + 0.02, col)


def glass_door(b, side, pos, a, z0, w=1.0, h=2.2):
    """A glazed aluminium door in an opening: steel frame, a full glass leaf 10 cm in, a steel push bar."""
    bm, l, r, t = b.bm, a - w / 2, a + w / 2, z0 + h
    _quad(bm, side, pos, [(l, z0, -0.1), (r, z0, -0.1), (r, t, -0.1), (l, t, -0.1)], GLASS, dk.OUT[side])
    if not b.detail:
        return
    fw = 0.08
    alu = ("chair-steel", "metal")
    dk.wbox(bm, side, pos, l, l + fw, z0, t, -0.14, 0.0, alu)
    dk.wbox(bm, side, pos, r - fw, r, z0, t, -0.14, 0.0, alu)
    dk.wbox(bm, side, pos, l + fw, r - fw, t - fw, t, -0.14, 0.0, alu)
    dk.wbox(bm, side, pos, l + fw, r - fw, z0, z0 + 0.2, -0.12, -0.08, alu)
    dk.wbox(bm, side, pos, l + 0.15, r - 0.15, z0 + 1.0, z0 + 1.05, -0.09, -0.03, STEEL)
    dk.wbox(bm, side, pos, l - fw, r + fw, t, t + 0.14, 0.0, 0.04, DARK)


def lockers(lod):
    name = LOCKERS
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.4
    body = BODY[name]
    y0, x0, x1 = body["y0"], -body["hw"], body["hw"]
    g0, g1, z0, z1 = -3.0, 1.45, 0.75, 2.65
    door_a, door_w = 2.45, 1.5          # a wide double glass entrance beside the glazing
    windows = [("back", -1.6, 1.3, 1.0, 1.1, False), ("back", 1.6, 1.3, 1.0, 1.1, False)]
    shell(b, name, [((g0 + g1) / 2, g1 - g0, z0, z1)], [(door_a, door_w, 2.2)], windows)
    # the glazing and the locker wall 0.5 m behind the glass (0.61 m behind the wall face)
    depth = 0.61
    opening_box(b, "front", y0, g0, g1, z0, z1, depth, ("plaster", "plain"), ("plaster", "plain"))
    locker_wall(b, y0, g0, g1, z0, z1, depth)
    glazing(b, "front", y0, g0, g1, z0, z1, mullion=1.15)
    sill(b, "front", y0, g0, g1, z0)
    if b.detail:   # a slatted bench inside in front of the lockers
        dk.wbox(b.bm, "front", y0, g0 + 0.3, g1 - 0.3, z0 + 0.0, z0 + 0.06, -depth + 0.15, -depth + 0.4,
                ("timber-light", "planks_h"))
    for a in (door_a - door_w / 4, door_a + door_w / 4):
        glass_door(b, "front", y0, a, BASE, w=door_w / 2)
    dk.wbox(b.bm, "front", y0, door_a - 0.7, door_a + 0.7, 0.0, BASE - 0.02, 0.0, 0.5, ("stone", "plain"), c=0.01,
            lod=lod, over={"+z": ("stone", "plain", True)})
    b.gap("front", door_a - 0.8, door_a + 0.8)
    boot_heater_sign(b, name, "left", x0, y0 + 0.75, 1.35)
    roof_board(b, body, -0.4, 1.75, 0.6, KEY_GREEN, lambda bb, sd, ps, za, zb: key_marks(bb, sd, ps, za, zb, -0.4, 1.75))
    prop(b, name, "bench", "front", y0, -1.6, d=0.1, length=1.6)
    _boot_rack(b, name, "right", x1, 0.4)
    prop(b, name, "ski_rack", "left", x0, 1.2, d=0.1, pairs=2, pole_pairs=1)
    finish_snow(b, name)
    return b


def _boot_rack(b, name, side, pos, a):
    """A low two-rail boot dryer rack against the wall with four pairs of boots (LOD0)."""
    if not b.detail:
        return
    bm = b.bm
    for x in (a - 0.6, a + 0.6):
        dk.cbox(bm, k.P(side, pos, x - 0.03, 0.0, 0.05), k.P(side, pos, x + 0.03, 0.7, 0.4), DARK)
    for z in (0.3, 0.62):
        dk.cbox(bm, k.P(side, pos, a - 0.62, z, 0.05), k.P(side, pos, a + 0.62, z + 0.04, 0.4), ("timber", "planks_h"))
    cols = ("graphite", "turquoise", "lemon", "pink")
    for i in range(4):
        col = (cols[i], "plain")
        for dx in (-0.07, 0.07):
            x = a - 0.45 + i * 0.3 + dx
            z = 0.34 if i % 2 == 0 else 0.66
            dk.cbox(bm, k.P(side, pos, x - 0.05, z, 0.1), k.P(side, pos, x + 0.05, z + 0.24, 0.36), col)
    b.roll(k.P(side, pos, a - 0.6, 0.66, 0.22), k.P(side, pos, a + 0.6, 0.66, 0.22), 0.3, 0.06)
    record(b, name, "boot dryer rack", *k.P(side, pos, a, 0.0, 0.25).xy)


def _ski_rack_front(b, name, x0, x1, y, seed=0):
    if not b.detail:            # props on LOD0 only
        return
    s.mixed_rack(b, x0, x1, y, seed=seed)
    b.gap("front", x0 - 0.4, x1 + 0.4)
    record(b, name, "ski rack", (x0 + x1) / 2, y)


def wc_marks(b, side, pos, z0, z1, a=0.0, half_w=0.9):
    h = (z1 - z0) * 0.78
    person(b, side, pos, a - half_w * 0.45, z0 + (z1 - z0) * 0.11, h, False)
    person(b, side, pos, a + half_w * 0.45, z0 + (z1 - z0) * 0.11, h, True)
    if b.detail:
        mark(b, side, pos, a - 0.02, a + 0.02, z0 + 0.08, z1 - 0.08)


def open_door(b, y0, a, w, h, depth):
    """An entrance whose leaf stands open inwards against the hinge cheek, showing a wash basin with a tap and a
    mirror on the tiled back wall `depth` behind the face; LOD1 the dark room."""
    bm, l, r = b.bm, a - w / 2, a + w / 2
    z0, z1 = BASE, BASE + h
    if not b.detail:
        opening_box(b, "front", y0, l, r, z0, z1, depth, DARK, DARK)
        return
    opening_box(b, "front", y0, l, r, z0, z1, depth, TEAL, ("plaster", "plain"))      # teal tiles behind the basin
    # the leaf, swung 90 deg inwards against the right cheek
    dk.wbox(bm, "front", y0, r - 0.05, r - 0.01, z0, z1 - 0.02, -0.25, -0.25 - (w - 0.1), ("timber-light", "planks_v"))
    dk.wbox(bm, "front", y0, r - 0.09, r - 0.05, z0 + 0.95, z0 + 0.98, -0.45, -0.33, ("brass", "metal"))
    # frame and head trim
    for a0, a1 in ((l - 0.08, l), (r, r + 0.08)):
        dk.wbox(bm, "front", y0, a0, a1, z0, z1, -0.14, 0.0, DARK)
    dk.wbox(bm, "front", y0, l - 0.08, r + 0.08, z1, z1 + 0.14, 0.0, 0.04, DARK)
    # wash basin, tap and mirror on the back wall
    back = -depth + 0.005
    xb = a - 0.08
    dk.wbox(bm, "front", y0, xb - 0.24, xb + 0.24, z0 + 0.72, z0 + 0.86, back, back + 0.4, WHITE, c=0.02)
    dk.wbox(bm, "front", y0, xb - 0.05, xb + 0.05, z0 + 0.3, z0 + 0.72, back, back + 0.12, WHITE)
    dk.wbox(bm, "front", y0, xb - 0.02, xb + 0.02, z0 + 0.86, z0 + 1.0, back + 0.03, back + 0.14, STEEL)
    dk.wbox(bm, "front", y0, xb - 0.22, xb + 0.22, z0 + 1.1, z0 + 1.6, back, back + 0.02, GLASS)
    b.gap("front", l - 0.7, r + 0.7)


def toilets(lod):
    name = TOILETS
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.7
    body = BODY[name]
    y0, x0, x1 = body["y0"], -body["hw"], body["hw"]
    cy = (y0 + body["y1"]) / 2
    dw, dh = 0.9, 1.95
    windows = [("left", cy, 1.85, 0.7, 0.4, False), ("right", cy, 1.85, 0.7, 0.4, False),
               ("back", 0.0, 1.85, 0.9, 0.4, False)]
    shell(b, name, [(1.2, dw, BASE, BASE + dh)], [(-1.2, dw, dh)], windows)
    k.door(b, "front", y0, -1.2, BASE, w=dw, h=dh, ground=0.0, canopy=False, lamp=0, number=False, step=True,
           step_tag=("stone", "plain"), pool=False)
    open_door(b, y0, 1.2, dw, dh, 1.2)
    dk.wbox(b.bm, "front", y0, 1.2 - dw / 2 - 0.2, 1.2 + dw / 2 + 0.2, 0.0, BASE - 0.02, 0.0, 0.45,
            ("stone", "plain"), c=0.01, lod=lod, over={"+z": ("stone", "plain", True)})
    # a teal pictogram plate beside each door, low enough to stay clear of the Heavy lip at the game camera
    for x, skirt in ((-2.0, False), (2.0, True)):
        board(b, "front", y0, x, 1.0, 1.8, 0.3, TEAL)
        person(b, "front", y0, x, 1.1, 0.6, skirt)
    roof_board(b, body, 0.0, 0.9, 0.55, TEAL, lambda bb, sd, ps, za, zb: wc_marks(bb, sd, ps, za, zb, 0.0, 0.9))
    # ventilation chimney through the back slope, a steel stack with a rain cap
    vx, vy = -1.4, cy + 0.45
    ridge_z = body["eave"] + (body["y1"] - body["y0"]) / 2 * math.tan(math.radians(PITCH))
    top = ridge_z + 0.8
    dk.tube(b.bm, [(vx, vy, ridge_z - 0.4), (vx, vy, top)], 0.1, ("galvanised", "metal"), sides=8 if b.detail else 5)
    dk.tube(b.bm, [(vx, vy, top + 0.08), (vx, vy, top + 0.14)], 0.2, ("galvanised", "metal", True),
            sides=8 if b.detail else 5)
    if b.detail:
        for sx in (-1, 1):
            dk.beam(b.bm, (vx + sx * 0.09, vy, top - 0.02), (vx + sx * 0.09, vy, top + 0.09), 0.02, 0.02,
                    ("galvanised", "metal"))
    b.roll((vx - 0.15, vy, top + 0.14), (vx + 0.15, vy, top + 0.14), 0.4, 0.1)
    prop(b, name, "ski_rack", "left", x0, cy, d=0.08, pairs=2, pole_pairs=1)
    rubbish_bin(b, name, x1 + 0.2, y0 - 0.5)
    prop(b, name, "bench", "back", body["y1"], 0.9, d=0.1, length=1.4)
    finish_snow(b, name)
    return b


MAKERS = {PASS_OFFICE: pass_office, LOCKERS: lockers, TOILETS: toilets}
MIN_PROPS = 3


# --- scene, report, export (shared with build_services.py) ----------------------------------------------------------


def build_all(names, makers, review_x, collection, bake=True, only=None):
    PROPS.clear()
    col = s.collection(collection)
    for name in names:
        if only and name != only:
            continue
        root = s.empty(name, col)
        for lod in (0, 1):
            b = makers[name](lod)
            s.turn(b.bm)
            s.finish_part(b.bm, f"{name}_LOD{lod}", root, col, bake=bake, split=True, samples=32)
        root.location = (review_x[name], 0.0, 0.0)
    s.show(col, 0)
    return col


def wall_distance(walls, x, y):
    """Distance from (x, y) to the nearest wall rectangle (x0, y0, x1, y1); 0 inside."""
    best = 1e9
    for x0, y0, x1, y1 in walls:
        dx = max(x0 - x, 0.0, x - x1)
        dy = max(y0 - y, 0.0, y - y1)
        best = min(best, math.hypot(dx, dy))
    return best


def report(names, footprint, budget, walls, only=None, extra=None):
    lines, ok = [], True
    for name in names:
        if only and name != only:
            continue
        root = bpy.data.objects[name]
        objs = {o.name: o for o in root.children if o.type == "MESH"}
        t0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0])
        t1 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 1])
        cap0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0 and "_SnowCap_" in n])
        fw, fd = footprint[name]
        saved = root.location.copy()
        root.location = (0, 0, 0)
        bpy.context.view_layer.update()
        lo, hi = s.bounds(list(objs.values()))
        root.location = saved
        bpy.context.view_layer.update()
        fits = max(abs(lo[0]), abs(hi[0])) <= fw / 2 + 0.05 and max(abs(lo[1]), abs(hi[1])) <= fd / 2 + 0.05
        mats = s.materials(objs.values())
        mats_ok = all(m.startswith("MogulDetail") for m in mats)
        dists = [(kd, wall_distance(walls[name], x, y)) for kd, x, y in PROPS.get(name, [])]
        near = [kd for kd, d in dists if d <= 1.5]
        good = fits and t0 <= budget[name] and t1 <= LOD1_SHARE * budget[name] and mats_ok and len(near) >= MIN_PROPS
        note = ""
        if extra:
            g, note = extra(name)
            good &= g
        ok &= good
        lines.append(
            f"{name:26s} footprint {fw:.0f}x{fd:.0f}  x {lo[0]:+.2f}..{hi[0]:+.2f} y {lo[1]:+.2f}..{hi[1]:+.2f}"
            f" (exported, front +Y)  {'fits' if fits else 'OUTSIDE'}  top {hi[2]:.2f} m"
            f"  tris LOD0 {t0} (snow {cap0}) / {budget[name]}  LOD1 {t1} / {int(LOD1_SHARE * budget[name])}"
            f" ({t1 / budget[name]:.0%})  materials {'+'.join(mats)}"
            f"  props {', '.join(f'{kd} {d:.2f} m' for kd, d in dists)}{note}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export(name, folder):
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
        return mb.export_fbx(name, folder, dark=True)
    finally:
        for m, sl in zip(kids, slots):
            ba.restore_slots(m, sl)
        root.location = saved


# --- review -------------------------------------------------------------------------------------------------------


def append_neighbours(neighbours, col_name):
    col = s.collection(col_name)
    for path, root_name, x, rot in neighbours:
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


def side_by_side(names, collection, neighbours, centre, folder):
    """The designs and their neighbours at the default game camera, 70 and 150 m, Moderate look."""
    import review_kit as rk
    scene = bpy.context.scene
    saved = rk._Saved(scene)
    col = append_neighbours(neighbours, collection + "ReviewNeighbours")
    try:
        rk._remove_stage()
        sun, cam = rk.build_stage(scene)
        for o in bpy.data.collections[collection].all_objects:
            if o.type == "MESH":
                o.hide_render = mb.lod_of(o.name) != 0 or "_SnowCap_" in o.name
        for name in names:
            bpy.data.objects[name].rotation_euler = (0, 0, math.pi)
        path = None
        for d in (150.0, 70.0):
            eye = rk._orbit(Vector(centre), d, rk.game_pitch(d, rk.camera_limits()), 0.0)
            rk._aim(cam, eye, Vector(centre), rk.GAME_FOV, rk.GAME_FRAME)
            p = rk._render(os.path.join(folder, f"side_by_side_{d:.0f}m.png"))
            path = path or p
        return path
    finally:
        rk._remove_stage()
        saved.restore()
        for name in names:
            bpy.data.objects[name].rotation_euler = (0, 0, 0)
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(col)


def review(names, element, area, only=None):
    import review_kit
    out = {}
    for name in names:
        if only and name != only:
            continue
        root = bpy.data.objects[name]
        root.rotation_euler = (0.0, 0.0, math.pi)     # the front back to -Y for the review cameras
        try:
            res = review_kit.review(root, element[name], area=area, model=name, glow=False)
        finally:
            root.rotation_euler = (0.0, 0.0, 0.0)
        out[name] = {k_: v for k_, v in res.items() if k_ != "triangles"}
        print(res.get("triangles", ""))
    return out


def run(names, makers, review_x, collection, footprint, budget, walls, element, area, folder, blend, here,
        neighbours, centre, extra=None):
    a = s.args()
    only = a[a.index("--only") + 1] if "--only" in a else None
    s.reset_scene()
    col = build_all(names, makers, review_x, collection, bake="--no-bake" not in a, only=only)
    rep = report(names, footprint, budget, walls, only, extra)
    if not only:
        with open(os.path.join(here, "report.txt"), "w", newline="\n") as f:
            f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        print("REVIEW", review(names, element, area, only))
        if not only:
            print("SIDE BY SIDE", side_by_side(names, collection, neighbours, centre, os.path.join(here, "review")))
    if "--no-export" not in a and not only:
        print("EXPORTS", [export(n, folder) for n in names])
    if "--no-save" not in a and not only:
        s.show(col, 0)
        s.save(blend)


WALLS = {n: [(-BODY[n]["hw"], BODY[n]["y0"], BODY[n]["hw"], BODY[n]["y1"])] for n in NAMES}
NEIGHBOURS = (  # (blend, root, x, turn): a slope-side rental and the rescue station beside the three
    (os.path.join(ART, "buildings", "retail", "retail.blend"), "Retail_SlopeSideRental", 20.0, math.pi),
    (os.path.join(ART, "buildings", "services", "services.blend"), "Service_RescueStation", 36.0, math.pi),
)


def main():
    run(NAMES, MAKERS, REVIEW_X, COLLECTION, FOOTPRINT, BUDGET, WALLS, {n: "amenity" for n in NAMES},
        os.path.join("buildings", "amenities"), EXPORT_FOLDER, BLEND, HERE, NEIGHBOURS, (10.0, 0.0, 2.0))


if __name__ == "__main__":
    main()
