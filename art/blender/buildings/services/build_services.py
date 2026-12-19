"""The three service buildings at the look-and-feel detail level (game-art-detail-amenities-services; service building
models of game-play-build-service-buildings), built from the shared building parts (`building_parts`, as `k`) on the
detail kit like the amenities, with the report, the review set and the FBX export. The layout (FOOTPRINT, NAMES,
door positions and clearances, forecourts, object names) is the one of game-play-build-service-buildings; the
building-specific parts (sectional doors, floodlights, fuel pump, parts stack and drums, ambulance canopy, sled rack,
antenna mast, signs) are built here from kit primitives. Shared helpers (boards, lettering, canopy, banks, report,
export, review) come from ../amenities/build_amenities.py.

Headless (regenerates services.blend, report.txt, the review set and the three FBX files):
    blender -b --factory-startup --python art/blender/buildings/services/build_services.py
        [-- --no-export --no-bake --no-save --review --only <Name>]

Frame (Blender) while building: X = width, Y = depth with the FRONT (forecourt, doors) at -Y, Z up, pivot at the
footprint centre on the floor; the finished bmesh is turned 180 deg about Z so the forecourt faces Unity +Z.

Each building is an empty "Service_<Kind>" with four children:
    Service_<Kind>_LOD0 / _LOD1              body (MogulDetail_* + MogulDetailRoof, roof slot first)
    Service_<Kind>_SnowCap_LOD0 / _LOD1      Heavy snow (roof cap, rolls, icicles and on LOD0 the banks)
The distant level is the impostor baked in Unity (ServicePrefabBuilder).

Designs (ServiceBuildingCatalogue.cs; footprint width x depth, forecourt included):
- Maintenance garage 16 x 26: a steel-clad hall 14.6 x 13.2 m on a 1.2 m concrete plinth, front gable with two
  5.8 x 5.0 m sectional doors (panel-line grooves, a window row) at x = +-4, wall floodlights (glass, never lit), a
  fuel pump and a stack of spare parts and drums along the side walls, a 12 m concrete forecourt with two marked
  groomer bays.
- Rescue station 12 x 16: a timber garage wing in front with a red-and-white RESCUE sign band and the mountain-rescue
  emblem, an open 4.0 x 3.0 m garage (door leaf raised under the lintel) with a back wall, a floor and a static
  snowmobile with rescue sled built from vehicles.py, rescue sleds on a wall rack; a two-storey timber block behind
  with the emblem on its gables and an antenna mast.
- Medical centre 20 x 16: white plaster above a mid-grey roughcast plinth, large windows with dark trim, the red cross
  on a white field over the entrance and on both gables, glass doors and an ambulance bay under a canopy with an
  unlit lamp; no garage door.

Service buildings never light (building-night-lights): every glass and lamp face carries window seed 0
(`mb.export_fbx(dark=True)`), no `lit` kind is used and no light pool is drawn.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings"), os.path.join(ART, "buildings", "apartments"),
          os.path.join(ART, "buildings", "amenities"), os.path.join(ART, "services", "ski-school")):
    if p not in sys.path:
        sys.path.insert(0, p)

from mathutils import Vector  # noqa: E402

import build_amenities as am  # noqa: E402
import building_parts as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402
import ski_kit as s  # noqa: E402
import vehicles as veh  # noqa: E402

COLLECTION = "Services"
BLEND = os.path.join(HERE, "services.blend")
EXPORT_FOLDER = os.path.join("Buildings", "Services")
GARAGE, RESCUE, MEDICAL = "Service_MaintenanceGarage", "Service_RescueStation", "Service_MedicalCentre"
NAMES = (GARAGE, RESCUE, MEDICAL)
FOOTPRINT = {GARAGE: (16.0, 26.0), RESCUE: (12.0, 16.0), MEDICAL: (20.0, 16.0)}  # width x depth, forecourt included
ELEMENT = {GARAGE: "garage", RESCUE: "medical-rescue", MEDICAL: "medical-rescue"}
BUDGET = {n: mb.lod_budget(e, 0) for n, e in ELEMENT.items()}   # 14,000 / 10,000 / 10,000 LOD0 incl. Heavy snow
DOORS = {GARAGE: [(-4.0, 5.8, 5.0), (4.0, 5.8, 5.0)], RESCUE: [(0.0, 4.0, 3.0)], MEDICAL: []}  # (x, width, height)
DOOR_MIN = {GARAGE: (5.5, 4.5), RESCUE: (3.5, 2.8)}
WALLS = {GARAGE: [(-7.3, -0.8, 7.3, 12.4)], RESCUE: [(-5.4, -1.6, 5.4, 7.2)], MEDICAL: [(-9.3, -3.5, 9.3, 7.2)]}
REVIEW_X = {GARAGE: -24.0, RESCUE: 0.0, MEDICAL: 22.0}

WHITE, DARK, STEEL, GLASS = am.WHITE, k.DARK, k.STEEL, am.GLASS
CLAD = ("steel", "metal")                  # mid-grey steel cladding (light grey vanishes against snow, §8.9)
DOOR_LEAF = ("galvanised", "metal")
CONCRETE = ("concrete", "plain")
YELLOW = ("lift-yellow", "plain")
RED = ("signal-red", "plain")
ORANGE = ("rescue-orange", "plain")
FLOOD_GLASS = ("glass", "glass")
WHITE_PLASTER = ("snow", "plaster")       # the clinic's clean white render (look-and-feel §7.9)           # floodlight lenses: glass, seed 0 (never lit)


def sectional_door(b, side, pos, a, w, h, leaf=DOOR_LEAF, window_row=True):
    """A sectional door in an opening `storey` cut from the ground: a dark back plane 20 cm in, the leaf as sections
    (about 0.6 m) 12-18 cm in with 3 cm panel-line grooves between them, a row of glass lights in the second section
    from the top, a steel frame and a concrete lintel band; LOD1 one leaf plane."""
    bm, l, r = b.bm, a - w / 2, a + w / 2
    out = dk.OUT[side]
    if not b.detail:
        am._quad(bm, side, pos, [(l, 0.0, -0.15), (r, 0.0, -0.15), (r, h, -0.15), (l, h, -0.15)], leaf, out)
        b.gap(side, l - 0.3, r + 0.3)
        return
    am._quad(bm, side, pos, [(l, 0.0, -0.2), (r, 0.0, -0.2), (r, h, -0.2), (l, h, -0.2)], ("graphite", "plain"), out)
    n = max(4, round(h / 0.6))
    sh = h / n
    for i in range(n):
        z0, z1 = i * sh + (0.015 if i else 0.0), (i + 1) * sh - 0.015
        if window_row and i == n - 2:
            lights = 4
            lw = w / lights
            for j in range(lights):
                l0 = l + j * lw
                dk.wbox(bm, side, pos, l0, l0 + 0.18, z0, z1, -0.18, -0.12, leaf)
                dk.wbox(bm, side, pos, l0 + lw - 0.18, l0 + lw, z0, z1, -0.18, -0.12, leaf)
                am._quad(bm, side, pos, [(l0 + 0.18, z0, -0.16), (l0 + lw - 0.18, z0, -0.16), (l0 + lw - 0.18, z1, -0.16),
                                         (l0 + 0.18, z1, -0.16)], GLASS, out)
            continue
        dk.wbox(bm, side, pos, l, r, z0, z1, -0.18, -0.12, leaf, over={"-z": leaf, "+z": leaf})
    for a0, a1 in ((l - 0.12, l), (r, r + 0.12)):
        dk.wbox(bm, side, pos, a0, a1, 0.0, h, -0.2, 0.02, STEEL)
    dk.wbox(bm, side, pos, l - 0.12, r + 0.12, h, h + 0.12, -0.2, 0.02, STEEL)
    b.gap(side, l - 0.3, r + 0.3)


def floodlight(b, side, pos, a, z):
    """A wall floodlight: a bracket, a graphite housing tilted down and a glass lens (never lit; no night tag)."""
    if not b.detail:
        return
    bm = b.bm
    dk.beam(bm, k.P(side, pos, a, z, 0.0), k.P(side, pos, a, z, 0.3), 0.06, 0.06, ("graphite", "metal"))
    out = dk.OUT[side]
    al = dk.along_vec(side)
    down = (out * 0.5 - k.UP).normalized()
    c = k.P(side, pos, a, z - 0.08, 0.38)
    dk._obox(bm, c, (al, down.cross(al).normalized(), down), (0.22, 0.14, 0.08), ("graphite", "metal"), c=0.01)
    dk._obox(bm, c + down * 0.081, (al, down.cross(al).normalized(), down), (0.19, 0.11, 0.002), FLOOD_GLASS)


def fuel_pump(b, name, x, y):
    """A fuel pump on a concrete island: a red cabinet with a dark display, a hose on a holster and a roof cap."""
    if not b.detail:
        return
    bm = b.bm
    dk.cbox(bm, (x - 0.3, y - 0.7, 0.0), (x + 0.22, y + 0.7, 0.15), CONCRETE, c=0.02,
            over={"+z": ("concrete", "plain", True)})
    dk.cbox(bm, (x - 0.25, y - 0.4, 0.15), (x + 0.15, y + 0.4, 1.85), ("signal-red", "metal"), c=0.03)
    dk.cbox(bm, (x - 0.26, y - 0.25, 1.3), (x - 0.24, y + 0.25, 1.6), ("cab-glass", "plain"), c=0)
    dk.cbox(bm, (x - 0.3, y - 0.45, 1.85), (x + 0.2, y + 0.45, 1.92), WHITE, c=0.01, over={"+z": ("snow", "plain", True)})
    dk.tube(bm, [(x - 0.26, y + 0.3, 1.2), (x - 0.45, y + 0.35, 0.6), (x - 0.3, y + 0.45, 0.3),
                 (x - 0.26, y + 0.42, 1.0)], 0.025, ("graphite", "plain"), sides=5)
    b.roll((x - 0.05, y - 0.4, 1.92), (x - 0.05, y + 0.4, 1.92), 0.4, 0.1)
    am.record(b, name, "fuel pump", x, y)


def drums_and_parts(b, name, x, y0, y1):
    """Along a side wall: a pallet stack of spare parts (crates, a spare blade edge, a track plate) and a row of
    blue and red drums."""
    if not b.detail:
        return
    bm = b.bm
    yc = y0 + 1.0
    dk.cbox(bm, (x - 0.3, yc - 0.6, 0.0), (x + 0.3, yc + 0.6, 0.14), ("timber", "planks_h"), c=0.01)
    dk.cbox(bm, (x - 0.28, yc - 0.55, 0.14), (x + 0.28, yc + 0.05, 0.7), ("timber-light", "planks_h"), c=0.015)
    dk.cbox(bm, (x - 0.26, yc + 0.1, 0.14), (x + 0.26, yc + 0.55, 0.5), ("lift-orange", "metal"), c=0.015)
    dk.cbox(bm, (x - 0.24, yc - 0.5, 0.7), (x + 0.24, yc + 0.5, 0.78), ("graphite", "metal"), c=0.01,
            over={"+z": ("graphite", "metal", True)})
    b.roll((x, yc - 0.45, 0.78), (x, yc + 0.45, 0.78), 0.6, 0.1)
    am.record(b, name, "parts stack", x, yc)
    yy = yc + 1.1
    cols = (("chair-steel", "metal"), ("signal-red", "metal"), ("chair-steel", "metal"))
    while yy < y1 - 0.3:
        col = cols[int(yy * 7) % 3]
        dk.tube(bm, [(x, yy, 0.0), (x, yy, 0.88)], 0.29, col, sides=8)
        dk.tube(bm, [(x, yy, 0.3), (x, yy, 0.33)], 0.3, col, sides=8, caps=False)
        b.roll((x, yy - 0.15, 0.88), (x, yy + 0.15, 0.88), 0.4, 0.08)
        yy += 0.64
    am.record(b, name, "drums", x, (yc + 1.1 + y1) / 2)


def maintenance_garage(lod):
    name = GARAGE
    b = k.Build(lod)
    b.grid_step = 1.5
    b.icicle_share = 0.35
    x0, y0, x1, y1 = WALLS[name][0]
    eave, base = 5.4, 1.2
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    bm = b.bm
    fw, fd = FOOTPRINT[name]
    # concrete forecourt with the groomer bays (its top in the roof slot: snow levels)
    dk.gbox(bm, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), CONCRETE, step=None,
            over={"+z": ("concrete", "plain", True)}, skip=("-z", "+y"))
    for x in (-6.9, -1.1, 1.1, 6.9):
        dk.cbox(bm, (x - 0.06, -12.2, 0.0), (x + 0.06, y0 - 0.4, 0.008), YELLOW, c=0, skip=("-z",))
    for x in (-4.0, 4.0):
        dk.cbox(bm, (x - 2.9, -12.32, 0.0), (x + 2.9, -12.2, 0.008), YELLOW, c=0, skip=("-z",))
    dk.cbox(bm, (-0.15, y0 - 0.45, 0.0), (0.15, y0 - 0.15, 1.0), YELLOW, c=0.02, lod=lod)          # bollard
    b.roll((-0.1, y0 - 0.3, 1.0), (0.1, y0 - 0.3, 1.0), 0.3, 0.08)
    doors = DOORS[name]
    gaps = {"front": [(x - w / 2 - 0.15, x + w / 2 + 0.15) for x, w, _ in doors], "right": [(9.8, 11.2)]}
    k.plinth_ring(b, x0, x1, y0, y1, 0.0, base, tag=CONCRETE, gaps=gaps)
    openings = {"front": [(x, w, 0.0, h) for x, w, h in doors], "back": [], "left": [], "right": []}
    wins = []
    for side, pos in (("left", x0), ("right", x1)):
        for y in (1.8, 5.0, 8.2, 11.0):
            if side == "right" and y == 11.0:
                continue
            wins.append((side, pos, y))
    for side, pos, y in wins:
        openings[side].append((y, 1.4, 3.9, 4.8))
    for x in (-3.5, 3.5):
        openings["back"].append((x, 1.4, 3.9, 4.8))
    openings["right"].append((10.5, 1.0, base, base + 2.1))
    k.storey(b, x0, x1, y0, y1, base, eave, openings, CLAD)
    k.corners(b, x0, x1, y0, y1, base + 0.07, eave)
    for side, pos, y in wins:
        k.window(b, side, pos, y, 3.9, w=1.4, h=0.9, shutters=False)
    for x in (-3.5, 3.5):
        k.window(b, "back", y1, x, 3.9, w=1.4, h=0.9, shutters=False)
    k.door(b, "right", x1, 10.5, base, w=1.0, h=2.1, ground=0.0, canopy=False, lamp=0, number=False, step=False,
           pool=False)
    if b.detail:   # steel landing and stair to the side door, running along the wall (the side strip is 0.7 m)
        dk.cbox(bm, (x1 + 0.1, 9.9, base - 0.06), (x1 + 0.65, 11.1, base - 0.02), STEEL, c=0,
                over={"+z": ("steel", "metal", True)})
        for i in range(4):
            z = base - (i + 1) * base / 5
            dk.cbox(bm, (x1 + 0.1, 9.9 - (i + 1) * 0.28, z - 0.04), (x1 + 0.65, 9.9 - i * 0.28, z), STEEL, c=0,
                    over={"+z": ("steel", "metal", True)})
    for x, w, h in doors:
        sectional_door(b, "front", y0, x, w, h)
    ridge = k.roof(b, 0.0, cy, D, W, eave, along="y", pitch=17.0, over_side=0.35, over_gable=0.5,
                   seed=7, banks=False, rafter_step=2.0)
    for side, pos in (("front", y0), ("back", y1)):
        k.gable(b, side, pos, x0, x1, eave, pitch=17.0, window=None, tag=CLAD)
    # name board on the front gable: GARAGE in yellow on graphite, a louvre above it
    am.board(b, "front", y0, 0.0, 5.65, 6.35, 2.3, ("graphite", "plain"), frame=YELLOW)
    if b.detail:
        am.lettering(bm, "front", y0, "GARAGE", 0.0, 5.75, 0.1, 0.085, 0.1, YELLOW)
        dk.wbox(bm, "front", y0, -0.5, 0.5, 6.55, 7.05, 0.0, 0.06, ("graphite", "louvre"), c=0.01)
    else:
        dk.wbox(bm, "front", y0, -1.6, 1.6, 5.85, 6.15, 0.07, 0.09, YELLOW)
    for x in (-7.0, 0.0, 7.0):
        floodlight(b, "front", y0, x, 5.2)
    floodlight(b, "left", x0, 6.5, 4.95)
    floodlight(b, "right", x1, 3.0, 4.95)
    fuel_pump(b, name, x1 + 0.45, 2.5)
    drums_and_parts(b, name, x0 - 0.4, 0.5, 6.0)
    am.rubbish_bin(b, name, x0 - 0.4, 9.0)
    b.gap("front", -7.5, 7.5)       # the whole hall front: groomers drive in and out of both doors
    b.gap("right", 1.6, 3.4)
    b.gap("right", 8.6, 11.3)
    am.finish_snow_lines(b, FOOTPRINT[name], x0, x1, y0, y1)
    return b


# --- rescue station -------------------------------------------------------------------------------------------------


def rescue_emblem(b, side, pos, a, zc, size, d=0.0):
    """The mountain-rescue emblem: a white disc-like square field, an orange cross and a white edelweiss star at its
    centre (orange, never the medical red)."""
    bm = b.bm
    dk.wbox(bm, side, pos, a - size / 2, a + size / 2, zc - size / 2, zc + size / 2, d, d + 0.05, WHITE, c=0.01,
            lod=b.lod)
    dk.wbox(bm, side, pos, a - size / 2 + 0.05, a + size / 2 - 0.05, zc - size / 2 + 0.05, zc + size / 2 - 0.05,
            d + 0.05, d + 0.06, RED)
    arm, length = 0.26 * size, 0.78 * size
    am.mark(b, side, pos, a - length / 2, a + length / 2, zc - arm / 2, zc + arm / 2, d + 0.06, WHITE)
    am.mark(b, side, pos, a - arm / 2, a + arm / 2, zc - length / 2, zc + length / 2, d + 0.06, WHITE)
    if b.detail:
        for ang in (0.0, 60.0, 120.0):
            am.wall_bar(bm, side, pos, a, zc, 0.22 * size, 0.06 * size, ang, d + 0.075, d + 0.085, ("snow-shade", "plain"))
        am.mark(b, side, pos, a - 0.035 * size, a + 0.035 * size, zc - 0.035 * size, zc + 0.035 * size, d + 0.085,
                ("hay", "plain"))


def sign_band(b, y0, l, r, z0, z1):
    """The red-and-white sign band across the garage wing: a red board with white top and bottom stripes, the emblem
    at the left end and RESCUE in white block letters."""
    am.board(b, "front", y0, (l + r) / 2, z0, z1, (r - l) / 2, RED, frame=WHITE)
    h = z1 - z0
    if b.detail:
        for zz in (z0 + 0.06, z1 - 0.1):
            am.mark(b, "front", y0, l + 0.05, r - 0.05, zz, zz + 0.04, 0.085)
    rescue_emblem(b, "front", y0, l + h * 0.6, (z0 + z1) / 2, h * 0.9, d=0.07)
    unit = h * 0.5 / 5
    a = (l + r) / 2 + h * 0.4
    if b.detail:
        am.lettering(b.bm, "front", y0, "RESCUE", a, (z0 + z1) / 2 - 2.5 * unit, unit, 0.085, 0.1)
    else:
        am.mark(b, "front", y0, a - 11.5 * unit, a + 11.5 * unit, (z0 + z1) / 2 - 1.5 * unit, (z0 + z1) / 2 + 1.5 * unit)


def akja(bm, x, y, z0, length=2.4, width=0.7, tag=ORANGE):
    """A rescue akja standing upright against a wall on its tail (a shallow boat-shaped tub, open face to the wall)."""
    def ring(z, w, d):
        return [(x - w / 2, y, z), (x - w * 0.4, y - d * 0.7, z), (x, y - d, z), (x + w * 0.4, y - d * 0.7, z),
                (x + w / 2, y, z)]
    rings = [ring(z0, width * 0.55, 0.12), ring(z0 + 0.3, width * 0.95, 0.2), ring(z0 + length - 0.4, width, 0.22),
             ring(z0 + length, width * 0.5, 0.12)]
    dk.loft(bm, rings, tag, caps=True)


def sled_rack(b, name, side, pos, a):
    """A wall rack with two rescue akjas standing upright on a timber shelf, held by a steel rail."""
    if not b.detail:
        return
    bm = b.bm
    for i, da in enumerate((-0.45, 0.45)):
        p = k.P(side, pos, a + da, 0.0, 0.25)
        if side in ("left", "right"):
            # build in front-wall terms then map: akja faces out of the wall
            sgn = 1 if side == "right" else -1
            rings = []
            for z, w, dd in ((0.12, 0.38, 0.12), (0.42, 0.66, 0.2), (2.12, 0.7, 0.22), (2.52, 0.35, 0.12)):
                rings.append([(pos + sgn * 0.08, p.y - w / 2, z), (pos + sgn * (0.08 + dd * 0.7), p.y - w * 0.4, z),
                              (pos + sgn * (0.08 + dd), p.y, z), (pos + sgn * (0.08 + dd * 0.7), p.y + w * 0.4, z),
                              (pos + sgn * 0.08, p.y + w / 2, z)])
            dk.loft(bm, rings, ORANGE, caps=True)
        else:
            akja(bm, p.x, pos - 0.08, 0.12)
    dk.cbox(bm, k.P(side, pos, a - 0.95, 0.0, 0.0), k.P(side, pos, a + 0.95, 0.12, 0.4), ("timber", "planks_h"), c=0.01)
    dk.cbox(bm, k.P(side, pos, a - 0.95, 1.6, 0.0), k.P(side, pos, a + 0.95, 1.65, 0.35), STEEL, c=0)
    b.roll(k.P(side, pos, a - 0.8, 2.52, 0.18), k.P(side, pos, a + 0.8, 2.52, 0.18), 0.25, 0.06)
    am.record(b, name, "rescue sled rack", *k.P(side, pos, a, 0.0, 0.3).xy)


def parked_snowmobile(b, y_nose):
    """The static rescue snowmobile with its akja inside the open bay, from vehicles.py (LOD0 parts at LOD0, the LOD1
    parts on LOD1), its nose at `y_nose`."""
    bm = b.bm
    n0 = len(bm.verts)
    veh.snowmobile(bm, b.lod, dy=veh.SLED_SHIFT)
    veh.rescue_sled(bm, b.lod, dy=veh.SLED_SHIFT)
    bm.verts.ensure_lookup_table()
    shift = y_nose - (-1.55 + veh.SLED_SHIFT)
    for i in range(n0, len(bm.verts)):
        v = bm.verts[i]
        v.co.y += shift
        v.co.z = max(v.co.z, 0.0)


def antenna_mast(b, x, y, z0, top):
    """A steel antenna mast: a tube, two dipole cross bars, a whip and a small dish on a bracket."""
    bm = b.bm
    dk.tube(bm, [(x, y, z0), (x, y, top)], 0.05, STEEL, sides=6 if b.detail else 4)
    if not b.detail:
        return
    for z in (top - 1.4, top - 0.6):
        dk.beam(bm, (x - 0.5, y, z), (x + 0.5, y, z), 0.03, 0.03, STEEL)
        for sx in (-0.45, 0.45):
            dk.tube(bm, [(x + sx, y, z - 0.35), (x + sx, y, z + 0.35)], 0.012, STEEL, sides=4)
    dk.tube(bm, [(x, y, top), (x, y, top + 1.2)], 0.012, STEEL, sides=4)
    dk.beam(bm, (x, y, top - 2.2), (x, y - 0.3, top - 2.2), 0.04, 0.04, STEEL)
    dk.tube(bm, [(x, y - 0.3, top - 2.2), (x, y - 0.38, top - 2.2)], 0.22, WHITE, sides=8)


def rescue_station(lod):
    name = RESCUE
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.25
    x0, x1 = -5.4, 5.4
    W = x1 - x0
    fy0, fy1, beave = -1.6, 2.6, 4.6        # garage wing
    by0, by1, eave = 2.6, 7.2, 6.0          # two-storey block
    bm = b.bm
    fw, fd = FOOTPRINT[name]
    dk.gbox(bm, (-fw / 2, -fd / 2, -0.25), (fw / 2, fy0, 0.0), CONCRETE, step=None,
            over={"+z": ("concrete", "plain", True)}, skip=("-z", "+y"))
    bx, bw, bh = DOORS[name][0]
    base = 0.3
    # block: roughcast plinth, timber walls, windows; its front wall rises above the wing roof
    k.plinth_ring(b, x0, x1, by0, by1, 0.0, 0.6, tag=k.ROUGHCAST, sides=("back", "left", "right"))
    bcy = (by0 + by1) / 2
    bopen = {"back": [(xx, 1.0, 1.4, 2.5) for xx in (-3.2, 3.2)] + [(xx, 1.0, 4.0, 5.1) for xx in (-3.2, 0.0, 3.2)],
             "left": [(bcy - 1.4, 1.0, 1.4, 2.5)], "right": [(bcy - 1.4, 1.0, 1.4, 2.5)],
             "front": [(xx, 1.0, 4.0 + 0.95, 4.0 + 1.65) for xx in (-3.2, 3.2)]}
    k.storey(b, x0, x1, by0, by1, 0.6, eave, bopen, k.PLANKS, sides=("back", "left", "right"))
    k.storey(b, x0, x1, by0, by1, 5.0, eave, {"front": bopen["front"]}, k.PLANKS, sides=("front",))
    k.band(b, x0, x1, by0, by1, 3.2)
    k.corners(b, x0, x1, by0, by1, 0.67, eave)
    for side, pos in (("back", by1), ("left", x0), ("right", x1), ("front", by0)):
        for a, w, z0, z1 in bopen[side]:
            k.window(b, side, pos, a, z0, w=w, h=z1 - z0, shutters=side == "back" and z0 > 3)
    k.roof(b, 0.0, bcy, W, by1 - by0, eave, along="x", pitch=25.0, over_side=0.4, over_gable=0.4, seed=11, banks=False,
           rafter_step=2.0)
    for side, pos in (("left", x0), ("right", x1)):
        k.gable(b, side, pos, by0, by1, eave, window=None, centre=bcy)
        rescue_emblem(b, side, pos, bcy, eave + 0.55, 0.9)
    # garage wing: roughcast plinth, timber walls, the open bay and a side door
    gaps = {"front": [(bx - bw / 2 - 0.1, bx + bw / 2 + 0.1), (3.4 - 0.6, 3.4 + 0.6)]}
    k.plinth_ring(b, x0, x1, fy0, fy1, 0.0, base, tag=k.ROUGHCAST, gaps=gaps, sides=("front", "left", "right"))
    wopen = {"front": [(bx, bw, 0.0, bh), (3.6, 0.9, base, base + 2.1), (-3.9, 1.0, 1.3, 2.4)],
}

    k.storey(b, x0, x1, fy0, fy1, base, beave, wopen, k.PLANKS, sides=("front", "left", "right"))
    k.corners(b, x0, x1, fy0, fy1, base + 0.07, beave)
    k.window(b, "front", fy0, -3.9, 1.3, w=1.0, h=1.1, shutters=False)
    k.door(b, "front", fy0, 3.6, base, w=0.9, h=2.1, ground=0.0, canopy=False, lamp=0, number=False, step=True,
           step_tag=("stone", "plain"), pool=False)
    k.roof(b, 0.0, (fy0 + fy1) / 2, W, fy1 - fy0, beave, along="x", pitch=25.0, over_side=0.4, over_gable=0.4,
           seed=12, banks=False, rafter_step=2.0, gutters=True, downpipes=True)
    for side, pos in (("left", x0), ("right", x1)):
        k.gable(b, side, pos, fy0, fy1, beave, window=None, centre=(fy0 + fy1) / 2)
    # the open bay: room 7.6 m deep (under the block), door leaf raised under the lintel, floor, back wall
    depth = 7.6
    am.opening_box(b, "front", fy0, bx - bw / 2, bx + bw / 2, 0.0, bh, depth, ("plaster", "plain"), ("plaster", "plain"))
    l, r = bx - bw / 2, bx + bw / 2
    if b.detail:
        am._quad(bm, "front", fy0, [(l, 0.005, -0.2), (r, 0.005, -0.2), (r, 0.005, -depth), (l, 0.005, -depth)],
                 CONCRETE, k.UP)
        dk.wbox(bm, "front", fy0, l + 0.05, r - 0.05, bh - 0.12, bh - 0.04, -0.3, -3.3, ORANGE)    # raised leaf
        for a0 in (l + 0.02, r - 0.08):
            dk.wbox(bm, "front", fy0, a0, a0 + 0.06, 0.0, bh, -0.2, -0.26, STEEL)                 # guide rails
        # a tool wall and a stretcher on the back wall
        dk.wbox(bm, "front", fy0, l + 0.3, r - 0.3, 1.0, 2.2, -depth, -depth + 0.03, ("timber-light", "planks_h"))
        dk.wbox(bm, "front", fy0, l + 0.5, l + 1.1, 1.2, 1.9, -depth + 0.03, -depth + 0.2, ORANGE)
    for a0, a1 in ((l - 0.12, l), (r, r + 0.12)):
        dk.wbox(bm, "front", fy0, a0, a1, 0.0, bh, -0.18, 0.03, ORANGE, lod=lod)
    dk.wbox(bm, "front", fy0, l - 0.12, r + 0.12, bh, bh + 0.15, -0.18, 0.03, ORANGE, lod=lod)
    parked_snowmobile(b, fy0 + 1.0)
    b.gap("front", l - 0.4, r + 0.4)
    # the red-and-white sign band above the bay, under the Heavy lip's shadow line
    sign_band(b, fy0, -4.6, 2.6, bh + 0.25, bh + 0.95)
    antenna_mast(b, 4.0, bcy + 0.9, eave + 0.5, 10.0)
    sled_rack(b, name, "right", x1, -0.4)
    am._ski_rack_front(b, name, -4.9, -2.9, fy0 - 0.7, seed=3)
    am.prop(b, name, "bench", "left", x0, 4.4, d=0.12, length=1.5)
    am.rubbish_bin(b, name, 4.7, fy0 - 0.5)
    am.finish_snow_lines(b, FOOTPRINT[name], x0, x1, fy0, by1)
    return b


# --- medical centre -------------------------------------------------------------------------------------------------


def red_cross(b, side, pos, a, zc, size):
    """The red cross on a white field (arms 0.27 x and 0.78 x the field) in a dark frame."""
    dk.wbox(b.bm, side, pos, a - size / 2 - 0.08, a + size / 2 + 0.08, zc - size / 2 - 0.08, zc + size / 2 + 0.08,
            0.0, 0.04, DARK, c=0.01, lod=b.lod)
    dk.wbox(b.bm, side, pos, a - size / 2, a + size / 2, zc - size / 2, zc + size / 2, 0.04, 0.07, WHITE)
    arm, length = 0.27 * size, 0.78 * size
    am.mark(b, side, pos, a - length / 2, a + length / 2, zc - arm / 2, zc + arm / 2, 0.07, RED)
    am.mark(b, side, pos, a - arm / 2, a + arm / 2, zc - length / 2, zc + length / 2, 0.07, RED)
    b.roll(k.P(side, pos, a - size / 2, zc + size / 2 + 0.08, 0.03), k.P(side, pos, a + size / 2, zc + size / 2 + 0.08, 0.03),
           0.1, 0.07)


def medical_centre(lod):
    name = MEDICAL
    b = k.Build(lod)
    b.grid_step = 2.0
    b.icicle_share = 0.3
    x0, y0, x1, y1 = WALLS[name][0]
    eave, base, floor2 = 6.4, 0.8, 3.3
    W, D = x1 - x0, y1 - y0
    cy = (y0 + y1) / 2
    bm = b.bm
    fw, fd = FOOTPRINT[name]
    dk.gbox(bm, (-fw / 2, -fd / 2, -0.25), (fw / 2, y0, 0.0), CONCRETE, step=None,
            over={"+z": ("concrete", "plain", True)}, skip=("-z", "+y"))
    # ambulance bay markings and a kerb along the drop-off strip
    for x in (-2.9, 2.9):
        dk.cbox(bm, (x - 0.06, -7.6, 0.0), (x + 0.06, y0 - 0.5, 0.008), YELLOW, c=0, skip=("-z",))
    if b.detail:
        dk.cbox(bm, (-10.0, -7.95, 0.0), (10.0, -7.75, 0.12), ("stone", "plain"), c=0.01,
                over={"+z": ("stone", "plain", True)})
        for x in (-1.2, 1.2):
            dk.cbox(bm, (x - 0.9, -7.4, 0.0), (x + 0.9, -7.25, 0.008), YELLOW, c=0, skip=("-z",))
    door_w = 2.4
    gaps = {"front": [(-door_w / 2 - 0.1, door_w / 2 + 0.1)]}
    k.plinth_ring(b, x0, x1, y0, y1, 0.0, base, tag=("rock", "plaster"), gaps=gaps)
    ground = {sd: [] for sd in k.SIDES}
    upper = {sd: [] for sd in k.SIDES}
    pos = {"front": y0, "back": y1, "left": x0, "right": x1}
    wins = []
    for xx in (-7.4, -4.8, 4.8, 7.4):
        wins.append(("front", xx, 1.4, 2.0, 1.5))     # large ground-floor windows beside the ambulance bay
    for xx in (-7.4, -4.8, 4.8, 7.4):
        wins.append(("front", xx, 4.3, 1.3, 1.3))
    for xx in (-6.0, -2.0, 2.0, 6.0):
        wins.append(("back", xx, 1.5, 1.4, 1.4))
        wins.append(("back", xx, 4.3, 1.3, 1.3))
    for side in ("left", "right"):
        wins.append((side, 4.6, 1.5, 1.3, 1.4))
        wins.append((side, -1.4, 1.5, 1.3, 1.4))
    for side, a, sl, w, h in wins:
        (ground if sl < floor2 else upper)[side].append((a, w, sl, sl + h))
    ground["front"].append((0.0, door_w, base, base + 2.4))
    k.storey(b, x0, x1, y0, y1, base, floor2, ground, WHITE_PLASTER)
    k.band(b, x0, x1, y0, y1, floor2 - 0.08)
    k.storey(b, x0, x1, y0, y1, floor2, eave, upper, WHITE_PLASTER)
    k.corners(b, x0, x1, y0, y1, base + 0.07, eave)
    for side, a, sl, w, h in wins:
        k.window(b, side, pos[side], a, sl, w=w, h=h, shutters=False)
    # glass entrance doors (double) and the step
    for a in (-door_w / 4, door_w / 4):
        am.glass_door(b, "front", y0, a, base, w=door_w / 2, h=2.4)
    dk.wbox(bm, "front", y0, -door_w / 2 - 0.4, door_w / 2 + 0.4, 0.0, base - 0.02, 0.0, 0.6, ("stone", "plain"),
            c=0.01, lod=lod, over={"+z": ("stone", "plain", True)})
    if b.detail:   # a ramp step down to the bay
        dk.wbox(bm, "front", y0, -door_w / 2 - 0.4, door_w / 2 + 0.4, 0.0, base * 0.5, 0.6, 1.1, ("stone", "plain"),
                c=0.01, over={"+z": ("stone", "plain", True)})
    # the ambulance bay canopy: 6.4 x 3.4 m at 3.4 m on two posts, an unlit lamp under it
    am.canopy(b, "front", y0, -3.2, 3.2, 3.4, 3.4, posts=(-3.05, 3.05), icicle_seed=9)
    am.pendant_lamp(b, "front", y0, 0.0, 3.4, 1.9)
    b.gap("front", -4.0, 4.0)
    ridge = k.roof(b, 0.0, cy, W, D, eave, along="x", pitch=25.0, over_side=0.4, over_gable=0.45, seed=13,
                   banks=False, rafter_step=1.6)
    for side, p in (("left", x0), ("right", x1)):
        k.gable(b, side, p, y0, y1, eave, window=None, centre=cy, tag=WHITE_PLASTER)
        red_cross(b, side, p, cy, eave + 0.9, 1.6)
    red_cross(b, "front", y0, 0.0, 4.85, 1.5)
    # props: bench, rubbish bin, a wheelchair-ramp rail and a ski rack for the patients' skis
    am.prop(b, name, "bench", "front", y0, -6.1, d=0.12, length=1.6)
    am.rubbish_bin(b, name, -3.8, y0 - 0.5)
    am._ski_rack_front(b, name, 5.2, 7.0, y0 - 0.7, seed=5)
    am.finish_snow_lines(b, FOOTPRINT[name], x0, x1, y0, y1)
    return b


MAKERS = {GARAGE: maintenance_garage, RESCUE: rescue_station, MEDICAL: medical_centre}


def door_report(name):
    """The garage door clearances (DOOR_MIN): every modelled opening at least the minimum."""
    if name not in DOOR_MIN:
        return True, ""
    mw, mh = DOOR_MIN[name]
    good = all(w >= mw and h >= mh for _, w, h in DOORS[name])
    return good, "  doors " + ", ".join(f"{w:.1f}x{h:.1f}" for _, w, h in DOORS[name]) + f" (min {mw}x{mh})"


NEIGHBOURS = (  # a slope-side rental and the pass office beside the three
    (os.path.join(ART, "buildings", "retail", "retail.blend"), "Retail_SlopeSideRental", 40.0, math.pi),
    (os.path.join(ART, "buildings", "amenities", "amenities.blend"), "Amenity_PassOffice", 53.0, math.pi),
)


def main():
    am.run(NAMES, MAKERS, REVIEW_X, COLLECTION, FOOTPRINT, BUDGET, WALLS, ELEMENT, os.path.join("buildings", "services"),
           EXPORT_FOLDER, BLEND, HERE, NEIGHBOURS, (14.0, 0.0, 2.0), extra=door_report)


if __name__ == "__main__":
    main()
