"""Visitor cars, their roof loads and the shuttle bus at the look-and-feel detail level (game-art-detail-cars-buses
design D1-D10; look-and-feel §7.11, §4.1, §5, §6.1, recipe §8), built on the shared detail kit with the finish step,
the AO bake, the report, the review set and the FBX export into Content/Models/Vehicles.

Headless (regenerates road_vehicles.blend, road_report.txt, the review set and the FBX files):
    blender -b --factory-startup --python art/blender/vehicles/build_road_vehicles.py
        [-- --no-export --no-bake --no-save --review --only <Name>]

Frame: 1 unit = 1 m, Z up, origin on the ground at the centre of the footprint, the front at -Y (the export turns the
meshes 180 deg about Z, so the nose is +Z in Unity, like build_vehicles.py). Each model is an empty <Name> with
"<Name>_LOD0/1/2" (the body) and "<Name>_Lamps_LOD0/1/2" (the light lenses: head lights `lit-warm`, tail lights
`signal-red`, the bus's destination board `lit-warm`), drawn by the presenter as a lit or an unlit instanced draw
(design D6). Roof loads have LOD0 and LOD1 only and no lamps; their origin is the middle of their underside, which
the presenter puts on the roof (ROOF_Z).

Paint (design D5): body panels are tagged PAINT = (`snow`, `metal`): the white swatch with the metal kind. After the
AO bake (which writes R only) `paint_mask` sets vertex colour B = 1 on exactly those faces, and the shared detail
material multiplies them by the per-draw `_PaintTint` (the car's palette colour, `brand` for the bus). Everything
else keeps B = 0 and its own swatch. The palette atlas has no free cells: no new swatches (white `snow`, lens
`lit-warm` and `signal-red`, plates `cladding`, glass `cab-glass`, trim `graphite`, tyres `rubber`, rims `steel`, bus
roof `concrete`, skis in `rental-blue` / `signal-red` / `lemon` / `graphite`).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
for p in (HERE, ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "RoadVehicles"
BLEND = os.path.join(HERE, "road_vehicles.blend")
REPORT = os.path.join(HERE, "road_report.txt")
REVIEW = os.path.join(HERE, "review")
EXPORT_FOLDER = "Vehicles"

PAINT = ("snow", "metal")          # painted panels: paint mask B = 1 (design D5)
WHITE = ("snow", "plain")          # the bus's white band (never painted)
GLASS = ("cab-glass", "glass")
TRIM = ("graphite", "plain")
RUBBER = ("rubber", "plain")
RIM = ("steel", "metal")
PLATE = ("cladding", "plain")      # plain light-grey number plates, no text
ROOF_GREY = ("concrete", "plain")  # the bus roof (§8.9: white vanishes against snow)
HEAD = ("lit-warm", "plain")
TAIL = ("signal-red", "plain")
SKIS = (("rental-blue", "plain"), ("signal-red", "plain"), ("lemon", "plain"), ("graphite", "plain"))

HATCH, ESTATE, VAN = "Vehicle_Car_Hatchback", "Vehicle_Car_Estate", "Vehicle_Car_Van"
ROOF_BOX, SKI_RACK, BUS = "Vehicle_CarRoofBox", "Vehicle_CarSkiRack", "Vehicle_ShuttleBus"
CARS = (HATCH, ESTATE, VAN)
LOADS = (ROOF_BOX, SKI_RACK)
NAMES = CARS + LOADS + (BUS,)

# Triangle budgets (design D10): (LOD0, LOD1, LOD2). A car's LOD0 / LOD1 include its heaviest roof load.
BUDGET = {HATCH: (2500, 750, 120), ESTATE: (2500, 750, 120), VAN: (2500, 750, 120), BUS: (4000, 1200, 150)}

# Length, width, roof height (m): today's CarMeshes sizes, the bus 12 x 2.5 x 3.2.
SIZE = {HATCH: (3.9, 1.75, 1.5), ESTATE: (4.7, 1.8, 1.5), VAN: (5.4, 2.0, 2.4), BUS: (12.0, 2.5, 3.2)}
ROOF_Z = {HATCH: 1.5, ESTATE: 1.5, VAN: 2.4}

# Body profile per car: key stations (y from the nose, bottom, belt, top, roof half-width share, zone of the segment
# after the station). Zones: nose, bonnet, screen (windscreen), cabin (side windows), pillar (B-pillar), rear (rear
# window / tailgate), tail. Wheel radius, tyre width and axle positions (y from the nose).
PROFILE = {
    HATCH: dict(r=0.31, tw=0.19, axles=(0.78, 3.18), keys=[
        (0.00, 0.34, 0.70, 0.70, 0.80, "nose"), (0.18, 0.30, 0.80, 0.84, 0.86, "bonnet"),
        (1.05, 0.30, 0.90, 0.96, 0.86, "screen"), (1.72, 0.30, 0.93, 1.47, 0.80, "cabin"),
        (2.30, 0.30, 0.94, 1.50, 0.80, "pillar"), (2.42, 0.30, 0.94, 1.50, 0.80, "cabin"),
        (3.42, 0.30, 0.95, 1.47, 0.79, "rear"), (3.70, 0.32, 0.95, 1.02, 0.82, "tail"), (3.90, 0.38, 0.90, 0.95, 0.84, None)]),
    ESTATE: dict(r=0.32, tw=0.2, axles=(0.88, 3.72), keys=[
        (0.00, 0.34, 0.70, 0.70, 0.80, "nose"), (0.20, 0.30, 0.80, 0.84, 0.86, "bonnet"),
        (1.25, 0.30, 0.90, 0.96, 0.86, "screen"), (1.95, 0.30, 0.93, 1.47, 0.80, "cabin"),
        (2.70, 0.30, 0.94, 1.50, 0.80, "pillar"), (2.82, 0.30, 0.94, 1.50, 0.80, "cabin"),
        (4.40, 0.30, 0.95, 1.48, 0.80, "rear"), (4.58, 0.32, 0.95, 1.00, 0.84, "tail"), (4.70, 0.38, 0.90, 0.95, 0.84, None)]),
    VAN: dict(r=0.34, tw=0.21, axles=(0.95, 4.35), keys=[
        (0.00, 0.36, 0.80, 0.80, 0.80, "nose"), (0.22, 0.32, 0.98, 1.02, 0.86, "bonnet"),
        (0.70, 0.32, 1.10, 1.16, 0.88, "screen"), (1.35, 0.32, 1.25, 2.37, 0.86, "cabin"),
        (1.85, 0.32, 1.25, 2.40, 0.86, "pillar"), (1.97, 0.32, 1.25, 2.40, 0.86, "cabin"),
        (5.25, 0.32, 1.25, 2.38, 0.86, "rear"), (5.36, 0.34, 1.20, 2.30, 0.86, "tail"), (5.40, 0.38, 1.10, 2.20, 0.86, None)]),
}


# --- helpers ------------------------------------------------------------------------------------------------------


def _interp(keys, y, col):
    for a, b in zip(keys, keys[1:]):
        if a[0] <= y <= b[0]:
            t = 0.0 if b[0] == a[0] else (y - a[0]) / (b[0] - a[0])
            return a[col] + (b[col] - a[col]) * t
    return keys[-1][col] if y > keys[-1][0] else keys[0][col]


def _zone(keys, y):
    for a, b in zip(keys, keys[1:]):
        if a[0] <= y < b[0]:
            return a[5]
    return keys[-2][5]


def _ring(hw, z0, zb, zt, ht, lod):
    """(x, z, edge class) of a body section, counter-clockwise seen from the front; the class names the edge from the
    point to the next one."""
    zt = max(zt, zb + 0.03)
    if lod == 0:
        return [(-hw + 0.06, z0, "bottom"), (hw - 0.06, z0, "sill"), (hw, z0 + 0.08, "side"), (hw, zb - 0.04, "side"),
                (hw - 0.02, zb, "glass"), (ht, zt - 0.04, "edge"), (ht - 0.05, zt, "roof"), (-ht + 0.05, zt, "edge"),
                (-ht, zt - 0.04, "glass"), (-hw + 0.02, zb, "side"), (-hw, zb - 0.04, "side"), (-hw, z0 + 0.08, "sill")]
    return [(-hw + 0.06, z0, "bottom"), (hw - 0.06, z0, "sill"), (hw, z0 + 0.08, "side"), (hw, zb, "glass"),
            (ht, zt, "roof"), (-ht, zt, "glass"), (-hw, zb, "side"), (-hw, z0 + 0.08, "sill")]


def _tag(cls, zone):
    if cls in ("bottom", "sill"):
        return TRIM
    if cls == "glass":
        return GLASS if zone == "cabin" else PAINT
    if cls == "roof":
        return GLASS if zone in ("screen", "rear") else PAINT
    return PAINT


def body(bm, name, lod):
    """The lofted car body (design D2) with trapezoid wheel-arch cuts; returns the face list."""
    length, width, _ = SIZE[name]
    p = PROFILE[name]
    keys, r = p["keys"], p["r"]
    hw = width / 2
    ys = {k[0] for k in keys}
    if lod == 1:  # 6 body sections: nose, windscreen base and top, roof end, tail top, tail
        ys = {keys[0][0], keys[2][0], keys[3][0], keys[6][0], keys[7][0], keys[8][0]}
    arch = {}
    for a in p["axles"]:
        for dy, lift in ((-(r + 0.12), 0.0), (-r * 0.55, 1.0), (r * 0.55, 1.0), (r + 0.12, 0.0)):
            ys.add(a + dy)
            arch[round(a + dy, 4)] = lift
    ys = sorted(ys)
    rings, zones = [], []
    for y in ys:
        z0 = _interp(keys, y, 1)
        lift = arch.get(round(y, 4), 0.0)
        z0 = z0 + (2 * r + 0.04 - z0) * lift
        zb, zt, share = _interp(keys, y, 2), _interp(keys, y, 3), _interp(keys, y, 4)
        zb = max(zb, z0 + 0.14)
        ring = _ring(hw, z0, zb, zt, hw * share, lod)
        yy = -length / 2 + 0.03 + y * (length - 0.06) / length   # the bumpers stand 3 cm proud of nose and tail
        rings.append([(x, yy, z, c) for x, z, c in ring])
        zones.append(_zone(keys, y))
    vrings = [[bm.verts.new(Vector((x, y, z))) for x, y, z, _ in ring] for ring in rings]
    faces = []
    n = len(vrings[0])
    for i in range(len(vrings) - 1):
        ym = (rings[i][0][1] + rings[i + 1][0][1]) / 2
        axis = Vector((0.0, ym, (rings[i][0][2] + rings[i][6 if lod == 0 else 4][2]) / 2))
        for k in range(n):
            j = (k + 1) % n
            q = [vrings[i][k], vrings[i][j], vrings[i + 1][j], vrings[i + 1][k]]
            centre = sum((v.co for v in q), Vector()) / 4
            out = centre - axis
            out.y = 0.0
            faces.append(dk._face(bm, q, _tag(rings[i][k][3], zones[i]), out))
    faces.append(dk._face(bm, vrings[0], PAINT, Vector((0, -1, 0))))
    faces.append(dk._face(bm, vrings[-1], PAINT, Vector((0, 1, 0))))
    return faces


def wheel(bm, x_out, y, r, tw, lod, side, twin=False):
    """A tyre (`rubber`, 12 sides on LOD0, 8 on LOD1) with a 5-spoke `steel` rim on LOD0 (design D4)."""
    sides = 12 if lod == 0 else 8
    x_in = x_out - side * tw
    dk.tube(bm, [(x_in, y, r), (x_out, y, r)], r, RUBBER, sides=sides)
    if twin:
        dk.tube(bm, [(x_in - side * 0.02, y, r), (x_in - side * (tw + 0.02), y, r)], r, RUBBER, sides=sides)
    if lod == 0:
        rr = r * 0.62
        face = x_out + side * 0.006
        dk.tube(bm, [(x_out - side * 0.01, y, r), (face, y, r)], rr, RIM, sides=sides)
        dk.tube(bm, [(face, y, r), (face + side * 0.012, y, r)], rr * 0.22, RIM, sides=6)
        for k in range(5):
            ang = 2 * math.pi * k / 5 + math.pi / 2
            tip = Vector((face + side * 0.008, y + math.cos(ang) * rr * 0.92, r + math.sin(ang) * rr * 0.92))
            dk.beam(bm, (face + side * 0.008, y, r), tip, 0.05, 0.016, RIM, up=(side, 0, 0))


def wheels(bm, name, lod):
    length, width, _ = SIZE[name]
    p = PROFILE[name]
    for a in p["axles"]:
        for side in (1, -1):
            wheel(bm, side * (width / 2 - 0.02), a - length / 2, p["r"], p["tw"], lod, side)


def car_parts(bm, name, lod):
    """Bumpers, grille, plates, mirrors and the van's sliding-door seam (design D2, D3)."""
    length, width, _ = SIZE[name]
    keys = PROFILE[name]["keys"]
    hw, y0, y1 = width / 2, -length / 2, length / 2
    c = 0.025 if lod == 0 else 0.0
    dk.cbox(bm, (-hw + 0.03, y0, 0.24), (hw - 0.03, y0 + 0.2, 0.5), TRIM, c=c, lod=lod)
    dk.cbox(bm, (-hw + 0.03, y1 - 0.2, 0.26), (hw - 0.03, y1, 0.52), TRIM, c=c, lod=lod)
    nose_z = keys[0][3]
    dk.cbox(bm, (-0.42, y0 + 0.015, 0.5), (0.42, y0 + 0.06, nose_z - 0.06), TRIM, c=0.01 if lod == 0 else 0.0, lod=lod)
    if lod == 0:
        dk.cbox(bm, (-0.26, y0 - 0.004, 0.3), (0.26, y0 + 0.01, 0.42), PLATE, c=0.0)
        dk.cbox(bm, (-0.26, y1 - 0.04, 0.56), (0.26, y1 - 0.02, 0.68), PLATE, c=0.0)
        ym = keys[2][0] - length / 2 + 0.12
        zb = keys[2][2]
        for side in (1, -1):
            x0, x1 = side * (hw - 0.02), side * (hw + 0.1)
            dk.cbox(bm, (min(x0, x1) - 0.02 * side, ym, zb - 0.04), (max(x0, x1) - 0.02 * side, ym + 0.12, zb + 0.09), PAINT, c=0.02)
    if name == VAN and lod == 0:
        for y in (-0.55, 0.62):  # sliding door on the kerb side (-X, the right-hand side facing -Y)
            dk.cbox(bm, (-hw - 0.006, y, 0.42), (-hw + 0.004, y + 0.025, 2.2), TRIM, c=0.0)
        dk.cbox(bm, (-hw - 0.006, -0.55, 2.2), (-hw + 0.004, 0.645, 2.225), TRIM, c=0.0)


def car_lamps(bm, name, lod):
    length, width, _ = SIZE[name]
    keys = PROFILE[name]["keys"]
    hw, y0, y1 = width / 2, -length / 2, length / 2
    hz = keys[0][3] - 0.08
    tz = keys[-1][3] - 0.12
    for side in (1, -1):
        xa, xb = side * (hw - 0.08), side * (hw - 0.36)
        dk.cbox(bm, (min(xa, xb), y0 + 0.02, hz - 0.1), (max(xa, xb), y0 + 0.05, hz), HEAD, c=0.0)
        xa, xb = side * (hw - 0.05), side * (hw - 0.25)
        dk.cbox(bm, (min(xa, xb), y1 - 0.05, tz - 0.22), (max(xa, xb), y1 - 0.015, tz), TAIL, c=0.0)


def car_far(bm, lamps, name):
    """LOD2 (design D9): a paint block, the glass band, the roof, four dark wheel blocks and two light quads."""
    length, width, height = SIZE[name]
    keys, p = PROFILE[name]["keys"], PROFILE[name]
    hw, y0 = width / 2, -length / 2
    belt = keys[3][2]
    c0, c1 = keys[2][0] + y0 + 0.2, keys[6][0] + y0 + 0.2
    dk.cbox(bm, (-hw, y0, 0.3), (hw, -y0, belt), PAINT, c=0.0, skip=("-z",))
    dk.cbox(bm, (-hw * 0.86, c0, belt), (hw * 0.86, c1, height - 0.08), GLASS, c=0.0, skip=("-z", "+z"))
    dk.cbox(bm, (-hw * 0.86, c0, height - 0.08), (hw * 0.86, c1, height), PAINT, c=0.0, skip=("-z",))
    for a in p["axles"]:
        for side in (1, -1):
            xa, xb = side * (hw - 0.01), side * (hw - 0.01 - p["tw"])
            dk.cbox(bm, (min(xa, xb), a + y0 - p["r"], 0.0), (max(xa, xb), a + y0 + p["r"], 0.3), RUBBER, c=0.0,
                    skip=("-z", "+z"))
    z = keys[0][3] - 0.12
    dk._poly(lamps, [(-hw + 0.08, y0 - 0.01, z), (hw - 0.08, y0 - 0.01, z), (hw - 0.08, y0 - 0.01, z + 0.1),
                  (-hw + 0.08, y0 - 0.01, z + 0.1)], HEAD, Vector((0, -1, 0)))
    lamps_y = -y0 + 0.01
    dk._poly(lamps, [(-hw + 0.05, lamps_y, 0.75), (hw - 0.05, lamps_y, 0.75), (hw - 0.05, lamps_y, 0.85),
                     (-hw + 0.05, lamps_y, 0.85)], TAIL, Vector((0, 1, 0)))


# --- roof loads (design D7) ---------------------------------------------------------------------------------------


def roof_box(bm, lod):
    """A rounded `graphite` roof box 1.7 x 0.8 x 0.4 m on two steel feet."""
    if lod == 0:
        rings = []
        for y, s, z0, z1 in ((-0.85, 0.75, 0.12, 0.3), (-0.75, 0.95, 0.09, 0.38), (-0.45, 1.0, 0.08, 0.42),
                             (0.6, 1.0, 0.08, 0.42), (0.8, 0.95, 0.09, 0.39), (0.85, 0.8, 0.12, 0.33)):
            hw = 0.4 * s
            rings.append([(-hw, y, z0), (hw, y, z0), (hw + 0.02, y, (z0 + z1) / 2), (hw - 0.06, y, z1),
                          (-hw + 0.06, y, z1), (-hw - 0.02, y, (z0 + z1) / 2)])
        dk.loft(bm, rings, ("graphite", "metal"))
        for y in (-0.4, 0.4):
            dk.cbox(bm, (-0.3, y - 0.03, 0.0), (0.3, y + 0.03, 0.08), RIM, c=0.0)
    else:
        dk.cbox(bm, (-0.4, -0.85, 0.05), (0.4, 0.85, 0.42), ("graphite", "metal"), c=0.0)


def ski_rack(bm, lod):
    """Two `steel` bars across the roof with four pairs of skis lying along it."""
    for y in (-0.45, 0.45):
        dk.cbox(bm, (-0.72, y - 0.025, 0.04), (0.72, y + 0.025, 0.08), RIM, c=0.0)
        if lod == 0:
            for x in (-0.68, 0.68):
                dk.cbox(bm, (x - 0.03, y - 0.03, 0.0), (x + 0.03, y + 0.03, 0.04), TRIM, c=0.0)
    for i, x in enumerate((-0.5, -0.17, 0.17, 0.5)):
        tag = SKIS[i]
        if lod == 0:
            for dx in (-0.05, 0.05):
                dk.cbox(bm, (x + dx - 0.04, -0.82, 0.08), (x + dx + 0.04, 0.88, 0.1), tag, c=0.0)
                dk.beam(bm, (x + dx, -0.82, 0.09), (x + dx, -0.92, 0.14), 0.08, 0.02, tag)
        else:
            dk.cbox(bm, (x - 0.09, -0.88, 0.08), (x + 0.09, 0.88, 0.1), tag, c=0.0)


# --- shuttle bus (design D8) --------------------------------------------------------------------------------------

BUS_AXLES = (-3.9, 2.5)
BUS_R, BUS_TW = 0.5, 0.28
BUS_FRONT, BUS_BACK = -5.86, 4.8   # the body box; the windscreen leans out to -6.0, the ski box reaches to +6.0


def _bus_ring(z0):
    """(z, class) up the side: blue lower panel, white band, window band, blue upper panel, grey roof edge."""
    zs = [z0, z0 + 0.1]
    for z in (1.15, 1.4, 2.4, 2.85):
        zs.append(max(z, zs[-1] + 0.02))
    return zs


def bus_body(bm, lod):
    hw = 1.25
    ys = [BUS_FRONT, BUS_BACK]
    arch = {}
    for a in BUS_AXLES:
        for dy, lift in ((-(BUS_R + 0.14), 0.0), (-BUS_R * 0.6, 1.0), (BUS_R * 0.6, 1.0), (BUS_R + 0.14, 0.0)):
            ys.append(a + dy)
            arch[round(a + dy, 4)] = lift
    ys.sort()
    classes = ["bottom", "sill", "side", "band", "window", "upper", "edge", "roof", "stripe", "roof", "edge", "upper",
               "window", "band", "side", "sill"]
    tags = {"bottom": TRIM, "sill": TRIM, "side": PAINT, "band": WHITE, "window": GLASS, "upper": PAINT,
            "edge": PAINT, "roof": ROOF_GREY, "stripe": PAINT}   # blue roof edges and centre stripe: the bus stays blue from above
    vrings = []
    for y in ys:
        z0 = 0.35 + (2 * BUS_R + 0.08 - 0.35) * arch.get(round(y, 4), 0.0)
        zs = _bus_ring(z0)
        right = [(hw - 0.06, zs[0])] + [(hw, z) for z in zs[1:]] + [(hw - 0.1, 2.95), (0.25, 2.95)]
        ring = [(-hw + 0.06, zs[0])] + right + [(-x, z) for x, z in reversed(right[1:])]
        vrings.append([bm.verts.new(Vector((x, y, z))) for x, z in ring])
    n = len(vrings[0])
    for i in range(len(vrings) - 1):
        ym = (ys[i] + ys[i + 1]) / 2
        for k in range(n):
            j = (k + 1) % n
            q = [vrings[i][k], vrings[i][j], vrings[i + 1][j], vrings[i + 1][k]]
            centre = sum((v.co for v in q), Vector()) / 4
            out = centre - Vector((0.0, ym, 1.6))
            out.y = 0.0
            dk._face(bm, q, tags[classes[k]], out)
    dk._face(bm, vrings[0], PAINT, Vector((0, -1, 0)))
    dk._face(bm, vrings[-1], PAINT, Vector((0, 1, 0)))
    c = 0.03 if lod == 0 else 0.0
    # the raked windscreen, the front panel and bumper
    dk.beam(bm, (0.0, -5.99, 1.12), (0.0, -5.9, 2.5), 2.32, 0.03, GLASS, up=(0, 1, 0))
    dk.cbox(bm, (-hw + 0.02, -6.0, 0.3), (hw - 0.02, BUS_FRONT, 1.1), PAINT, c=c, lod=lod)
    dk.cbox(bm, (-hw + 0.04, -6.0, 0.3), (hw - 0.04, -5.92, 0.55), TRIM, c=c, lod=lod)
    dk.cbox(bm, (-hw + 0.02, -5.92, 2.5), (hw - 0.02, BUS_FRONT, 2.95), PAINT, c=c, lod=lod)
    # the air-conditioning hood (roof at 3.2 m) and the ski box at the back
    dk.cbox(bm, (-0.8, -1.2, 2.93), (0.8, 1.4, 3.2), ROOF_GREY, c=0.06 if lod == 0 else 0.0, lod=lod)
    dk.cbox(bm, (-1.12, BUS_BACK, 0.55), (1.12, 6.0, 1.6), TRIM, c=0.06 if lod == 0 else 0.0, lod=lod)
    # doors on the kerb side (-X): a two-leaf front door and a middle door, dark glass with recessed seams
    for y0, y1 in ((-5.6, -4.55), (-0.55, 0.6)):
        dk.cbox(bm, (-hw - 0.012, y0, 0.42), (-hw + 0.01, y1, 2.38), GLASS, c=0.0)
        if lod == 0:
            for y in (y0, (y0 + y1) / 2, y1):
                dk.cbox(bm, (-hw - 0.016, y - 0.02, 0.42), (-hw - 0.004, y + 0.02, 2.38), TRIM, c=0.0)
    if lod == 0:
        # window pillars: six windows per side in the band
        for side in (1, -1):
            for k in range(7):
                y = BUS_FRONT + 0.25 + k * (BUS_BACK - BUS_FRONT - 0.5) / 6
                if side < 0 and any(a - 0.1 <= y <= b + 0.1 for a, b in ((-5.6, -4.55), (-0.55, 0.6))):
                    continue
                x0, x1 = side * (hw - 0.004), side * (hw + 0.008)
                dk.cbox(bm, (min(x0, x1), y - 0.06, 1.4), (max(x0, x1), y + 0.06, 2.4), PAINT, c=0.0)
        # mirrors on arms at the front corners
        for side in (1, -1):
            dk.beam(bm, (side * hw, -5.75, 2.4), (side * (hw + 0.2), -5.95, 2.3), 0.04, 0.04, TRIM)
            x0, x1 = side * (hw + 0.14), side * (hw + 0.26)
            dk.cbox(bm, (min(x0, x1), -5.99, 1.85), (max(x0, x1), -5.92, 2.3), TRIM, c=0.015)
    for a in BUS_AXLES:
        for side in (1, -1):
            wheel(bm, side * (hw - 0.03), a, BUS_R, BUS_TW, lod, side, twin=a > 0)


def bus_lamps(bm, lod):
    hw = 1.25
    for side in (1, -1):
        xa, xb = side * (hw - 0.1), side * (hw - 0.45)
        dk.cbox(bm, (min(xa, xb), -6.01, 0.62), (max(xa, xb), -5.99, 0.8), HEAD, c=0.0)
        xa, xb = side * (1.12 - 0.06), side * (1.12 - 0.3)
        dk.cbox(bm, (min(xa, xb), 5.99, 0.7), (max(xa, xb), 6.01, 1.05), TAIL, c=0.0)
    dk.cbox(bm, (-0.95, -5.95, 2.6), (0.95, -5.87, 2.85), HEAD, c=0.0)   # destination board, glows with the lights


def bus_far(bm, lamps):
    hw = 1.25
    dk.cbox(bm, (-hw, -6.0, 0.35), (hw, 6.0, 1.4), PAINT, c=0.0, skip=("-z",))
    dk.cbox(bm, (-hw + 0.02, -6.0, 1.4), (hw - 0.02, BUS_BACK, 2.4), GLASS, c=0.0, skip=("-z", "+z"))
    dk.cbox(bm, (-hw, -6.0, 2.4), (hw, BUS_BACK, 2.95), PAINT, c=0.0, skip=("-z", "+z"))
    dk.cbox(bm, (-hw, -6.0, 2.95), (hw, BUS_BACK, 3.2), ROOF_GREY, c=0.0, skip=("-z",))
    for a in BUS_AXLES:
        for side in (1, -1):
            xa, xb = side * hw, side * (hw - 0.3)
            dk.cbox(bm, (min(xa, xb), a - BUS_R, 0.0), (max(xa, xb), a + BUS_R, 0.35), RUBBER, c=0.0,
                    skip=("-z", "+z"))
    dk._poly(lamps, [(-hw + 0.1, -6.01, 0.62), (hw - 0.1, -6.01, 0.62), (hw - 0.1, -6.01, 0.8), (-hw + 0.1, -6.01, 0.8)],
             HEAD, Vector((0, -1, 0)))
    dk._poly(lamps, [(-hw + 0.1, 6.01, 0.7), (hw - 0.1, 6.01, 0.7), (hw - 0.1, 6.01, 0.95), (-hw + 0.1, 6.01, 0.95)],
             TAIL, Vector((0, 1, 0)))


# --- objects --------------------------------------------------------------------------------------------------------


def levels(name):
    return (0, 1) if name in LOADS else (0, 1, 2)


def make(name, lod):
    """(body bmesh, lamps bmesh or None) of one level."""
    b, lamps = dk.new_bmesh(), dk.new_bmesh()
    if name in CARS:
        if lod == 2:
            car_far(b, lamps, name)
        else:
            body(b, name, lod)
            wheels(b, name, lod)
            car_parts(b, name, lod)
            car_lamps(lamps, name, lod)
    elif name == BUS:
        if lod == 2:
            bus_far(b, lamps)
        else:
            bus_body(b, lod)
            bus_lamps(lamps, lod)
    elif name == ROOF_BOX:
        roof_box(b, lod)
        lamps = None
    else:
        ski_rack(b, lod)
        lamps = None
    for bm in (b, lamps):
        if bm is None:
            continue
        ngons = [f for f in bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
    return b, lamps


def paint_mask(obj):
    """Vertex colour B = 1 on the PAINT faces (swatch `snow`, kind `metal`), 0 elsewhere (design D5); R (AO) and G
    (kind) stay. Runs after the AO bake."""
    mesh = obj.data
    sw, kd = mesh.attributes.get(dk.SWATCH_LAYER), mesh.attributes.get(dk.KIND_LAYER)
    ao = mesh.color_attributes.get(mb.AO_COLOUR)
    if sw is None or kd is None or ao is None:
        return 0
    s_code, k_code = mb.SWATCHES.index(PAINT[0]) + 1, mb.kind_code(PAINT[1])
    painted = 0
    for poly in mesh.polygons:
        on = sw.data[poly.index].value == s_code and kd.data[poly.index].value == k_code
        painted += on
        for li in poly.loop_indices:
            c = ao.data[li].color
            ao.data[li].color = (c[0], c[1], 1.0 if on else 0.0, c[3])
    return painted


def collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def build(name, col, location, bake=True):
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    objs = []
    for lod in levels(name):
        b, lamps = make(name, lod)
        for bm, obj_name in ((b, f"{name}_LOD{lod}"), (lamps, f"{name}_Lamps_LOD{lod}")):
            if bm is None:
                continue
            bad = dk.untagged_faces(bm)
            if bad:
                print(f"[road-vehicles] WARNING {obj_name}: {len(bad)} untagged faces")
            obj = dk.to_object(bm, obj_name, root, col)
            mb.finish(obj)
            objs.append(obj)
    root.location = location
    bpy.context.view_layer.update()
    for obj in objs:
        if bake and "_Lamps_" not in obj.name:
            mb.bake_ao(obj, ground=name not in LOADS, samples=32)
        paint_mask(obj)
    return root


def show(lod):
    for o in collection().all_objects:
        if o.type == "MESH":
            hidden = mb.lod_of(o.name) != lod
            o.hide_set(hidden)
            o.hide_render = hidden


def build_all(bake=True, only=None):
    col = collection()
    for i, name in enumerate(NAMES):
        if only and name not in only:
            continue
        build(name, col, (i * 16.0 if name == BUS else i * 4.0, 0.0, 0.0), bake=bake)
    show(0)


def _tris(name):
    o = bpy.data.objects.get(name)
    return mb.triangles(o) if o is not None else 0


def _extent(obj):
    vs = [v.co for v in obj.data.vertices]
    return [min(v[i] for v in vs) for i in range(3)], [max(v[i] for v in vs) for i in range(3)]


def report(only=None):
    lines, ok = [], True
    load = [max(_tris(f"{n}_LOD{lod}") for n in LOADS) for lod in (0, 1)]
    for name in NAMES:
        if only and name not in only:
            continue
        if name in LOADS:
            lines.append(f"{name:28s} tris LOD0 {_tris(name + '_LOD0')}  LOD1 {_tris(name + '_LOD1')}"
                         f"  painted faces {paint_faces(name + '_LOD0')}")
            continue
        t = [_tris(f"{name}_LOD{lod}") + _tris(f"{name}_Lamps_LOD{lod}") for lod in (0, 1, 2)]
        with_load = [t[0] + (load[0] if name in CARS else 0), t[1] + (load[1] if name in CARS else 0), t[2]]
        lo, hi = _extent(bpy.data.objects[f"{name}_LOD0"])
        L, W, H = SIZE[name]
        size_ok = abs(hi[1] - lo[1] - L) < 0.03 and abs(hi[2] - H) < 0.03 and abs(lo[2]) < 1e-4 \
            and abs(lo[1] + hi[1]) < 0.03
        good = size_ok and all(w <= b for w, b in zip(with_load, BUDGET[name]))
        ok &= good
        lines.append(f"{name:28s} L {hi[1] - lo[1]:.2f} W {hi[0] - lo[0]:.2f} (body {W}) H {hi[2]:.2f} z0 {lo[2]:+.3f} "
                     f"centre y {(lo[1] + hi[1]) / 2:+.2f}  tris LOD0 {with_load[0]} / {BUDGET[name][0]} "
                     f"LOD1 {with_load[1]} / {BUDGET[name][1]} LOD2 {with_load[2]} / {BUDGET[name][2]} "
                     f"(roof load incl.: {name in CARS})  lamps {_tris(name + '_Lamps_LOD0')}  "
                     f"painted faces {paint_faces(name + '_LOD0')}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def paint_faces(obj_name):
    o = bpy.data.objects.get(obj_name)
    ao = o.data.color_attributes.get(mb.AO_COLOUR) if o else None
    if ao is None:
        return 0
    return sum(1 for p in o.data.polygons if ao.data[p.loop_indices[0]].color[2] > 0.5)


# --- review -------------------------------------------------------------------------------------------------------


def _recolour(objs, swatch):
    """Review only: moves the paint faces' palette UV to `swatch` (the game tints them in the shader); returns the
    saved UVs."""
    saved = {}
    uv = mb.swatch_uv(swatch)
    for o in objs:
        layer = o.data.uv_layers.get("UVMap")
        ao = o.data.color_attributes.get(mb.AO_COLOUR)
        if layer is None or ao is None:
            continue
        saved[o.name] = [tuple(d.uv) for d in layer.data]
        for p in o.data.polygons:
            if ao.data[p.loop_indices[0]].color[2] > 0.5:
                for li in p.loop_indices:
                    layer.data[li].uv = uv
    return saved


def _restore(saved):
    for name, uvs in saved.items():
        layer = bpy.data.objects[name].data.uv_layers["UVMap"]
        for d, uv in zip(layer.data, uvs):
            d.uv = uv


def _lamp_material():
    """Review stand-in for the presenter's lit draw: the palette colour as emission (as build_vehicles.py)."""
    mat = bpy.data.materials.get("RoadVehicleLampReview")
    if mat is not None:
        return mat
    mat = bpy.data.materials.new("RoadVehicleLampReview")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(mb.PALETTE_PNG, check_existing=True)
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 2.0
    return mat


def _set_lamps(root, lit, saved):
    for o in root.children:
        if o.type == "MESH" and "_Lamps_" in o.name:
            if o.name not in saved:
                saved[o.name] = list(o.data.materials)
            o.data.materials.clear()
            for m in ([_lamp_material()] if lit else saved[o.name]):
                o.data.materials.append(m)
            if lit:
                for poly in o.data.polygons:
                    poly.material_index = 0


def lamp_views(rk, root, folder):
    """Close views at 21:00 with the lights lit (driving / in service) and unlit (parked / waiting)."""
    scene = bpy.context.scene
    saved = rk._Saved(scene)
    mats, out = {}, {}
    try:
        rk._remove_stage()
        sun, cam = rk.build_stage(scene)
        keep = {root, *root.children_recursive} | set(bpy.data.collections[rk.STAGE].objects)
        for o in scene.objects:
            if o not in keep:
                o.hide_render = True
        objs = [o for o in root.children if o.type == "MESH"]
        for o in objs:
            o.hide_render = not o.name.endswith("_LOD0")
        lo, hi, _ = rk._bounds([o for o in objs if not o.hide_render])
        centre, radius = (lo + hi) / 2, (hi - lo).length / 2
        d = rk._fit_distance(radius, rk.CLOSE_FOV, rk.CLOSE_FRAME)
        eye = rk._orbit(centre, d, 15.0, math.radians(-25.0))
        sun.data.energy = rk.MOON_STRENGTH
        sun.data.color = rk.MOON_COLOUR
        sun.rotation_euler = Vector((-0.6, 0.5, -0.62)).normalized().to_track_quat("-Z", "Y").to_euler()
        scene.world = rk._world("MogulReviewNight", rk.NIGHT_SKY, rk.NIGHT_SKY_STRENGTH)
        rk._aim(cam, eye, centre, rk.CLOSE_FOV, rk.CLOSE_FRAME)
        _set_lamps(root, True, mats)
        out["lamps_night_on"] = rk._render(os.path.join(folder, "lamps_night_on.png"))
        _set_lamps(root, False, mats)
        out["lamps_night_off"] = rk._render(os.path.join(folder, "lamps_night_off.png"))
    finally:
        _set_lamps(root, False, mats)
        rk._remove_stage()
        saved.restore()
    return out


CAR_COLOURS = ("signal-red", "rental-blue", "cabin-green", "snow-shade", "graphite", "lift-yellow", "rescue-orange",
               "galvanised")   # stand-ins for the eight `car-*` scene colours


def review(only=None):
    """The foundation review set per model (bus `brand`-like blue via rental-blue, cars in red), the lamp views lit
    and unlit at night (build_vehicles.lamp_views), and a lineup: the three cars side by side in one colour and eight
    cars in eight colours with roof loads, from the game camera at 40 m and 150 m."""
    import review_kit as rk
    out = {}
    for name in NAMES:
        if only and name not in only:
            continue
        root = bpy.data.objects[name]
        kids = [c for c in root.children if c.type == "MESH"]
        saved = _recolour(kids, "rental-blue" if name == BUS else "signal-red")
        try:
            folder = os.path.join(REVIEW, name)
            res = rk.review(root, "bus" if name == BUS else "car", folder=folder, glow=False, report=False)
            if name not in LOADS:
                res.update(lamp_views(rk, root, folder))
            out[name] = sorted(k for k in res if not k.endswith("pixels"))
        finally:
            _restore(saved)
    if not only:
        out["lineup"] = lineup(rk)
    return out


def lineup(rk):
    """Copies of the LOD0 cars on a row: three types in red, then eight in eight colours with roof loads."""
    scene = bpy.context.scene
    saved_scene = rk._Saved(scene)
    temp = []
    try:
        rk._remove_stage()
        sun, cam = rk.build_stage(scene)
        stage = set(bpy.data.collections[rk.STAGE].objects)
        for o in scene.objects:
            if o not in stage:
                o.hide_render = True

        def place(name, at, swatch, load=None):
            src = bpy.data.objects[f"{name}_LOD0"]
            parts = [src] + ([bpy.data.objects[f"{load}_LOD0"]] if load else [])
            for k, s in enumerate(parts):
                o = s.copy()
                o.data = s.data.copy()
                o.parent = None
                o.matrix_world = Matrix.Translation(Vector(at) + Vector((0, 0, ROOF_Z[name] if k else 0)))
                scene.collection.objects.link(o)
                o.hide_render = False
                temp.append(o)
                if k == 0:
                    _recolour([o], swatch)
        for i, name in enumerate(CARS):
            place(name, (i * 2.6 - 2.6, -6.0, 0.0), "signal-red")
        loads = (None, ROOF_BOX, SKI_RACK, None, ROOF_BOX, None, SKI_RACK, None)
        for i, swatch in enumerate(CAR_COLOURS):
            name = CARS[i % 3] if loads[i] != SKI_RACK else CARS[i % 2]
            place(name, (i * 2.6 - 9.1, 2.0, 0.0), swatch, loads[i])
        bpy.context.view_layer.update()
        out = {}
        for d in (40.0, 150.0):
            pitch = rk.game_pitch(d)
            eye = rk._orbit(Vector((0, -2, 0.8)), d, pitch, math.radians(-20.0))
            rk._aim(cam, eye, Vector((0, -2, 0.8)), math.radians(30.0), (1280, 720))
            out[f"lineup_{int(d)}m"] = rk._render(os.path.join(REVIEW, f"lineup_{int(d)}m.png"))
        return out
    finally:
        for o in temp:
            bpy.data.objects.remove(o, do_unlink=True)
        rk._remove_stage()
        saved_scene.restore()


# --- export -------------------------------------------------------------------------------------------------------


def export_all(only=None):
    """One FBX per model into Content/Models/Vehicles: root at the origin, the meshes turned 180 deg so the nose is
    +Z in Unity, every detail kind merged into one slot (one submesh per mesh), no face lights at night (dark: the
    lamps glow through the presenter's lit draw)."""
    import build_apartments as ba
    turn = Matrix.Rotation(math.pi, 4, "Z")
    paths = []
    for name in NAMES:
        if only and name not in only:
            continue
        root = bpy.data.objects[name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        kids = [c for c in root.children if c.type == "MESH"]
        for o in kids:
            o.hide_set(False)
            o.hide_render = False
            o.data.transform(turn)
        bpy.context.view_layer.update()
        slots = [ba.merge_detail_slots(o) for o in kids]
        try:
            paths.append(mb.export_fbx(name, EXPORT_FOLDER, dark=True))
        finally:
            for o, sl in zip(kids, slots):
                ba.restore_slots(o, sl)
                o.data.transform(turn)
            root.location = saved
    show(0)
    return paths


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = a[a.index("--only") + 1].split(",") if "--only" in a else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a, only=only)
    rep = report(only)
    if not only:
        with open(REPORT, "w", newline="\n") as fh:
            fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        print("REVIEW", review(only))
    if "--no-export" not in a:
        print("EXPORTS", export_all(only))
    if "--no-save" not in a and not only:
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
