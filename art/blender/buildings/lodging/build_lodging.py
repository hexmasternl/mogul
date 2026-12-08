"""The nine lodging designs (game-play-chalets-guesthouses-hostels design §7, tasks 3.1-3.3, lodging-models spec),
built from the apartment kit and the lodging kit, with the report, review renders and the FBX export.

Headless (regenerates art/blender/buildings/lodging/lodging.blend, report.txt, the review PNGs and the FBX files in
game/Assets/Mogul/Content/Models/Buildings/Lodging/):
    blender -b --factory-startup --python art/blender/buildings/lodging/build_lodging.py [-- --no-export --no-render]

Frame (Blender), as the apartments: X = width, Y = depth with the FRONT (entrance, deck) at -Y, Z up; the pivot is
the footprint centre on the floor. The floor slab fills the footprint (z -0.3..0); the poles under it come from the
placement result in Unity (ApartmentPoles), so there is no plinth. The side and back walls stand 0.2 m inside the
footprint so frames, sills and flower boxes stay inside it; the front wall stands further back behind the
entrance zone (deck, rack, canopy), whose top collects snow. Each level is 3.0 m; roofs overhang the walls 1.0 m.
The export turns the meshes 180 degrees about Z so the front faces Unity +Z.

Each design is an empty "Lodging_<Type>_<Size>" with four children:
    Lodging_<Type>_<Size>_LOD0 / _LOD1                  body (palette + MogulBuildingRoof -> BuildingRoof_{level})
    Lodging_<Type>_<Size>_SnowCap_LOD0 / _LOD1          Heavy snow cap (palette "snow")
The impostor is baked in Unity (LodgingPrefabBuilder).

How the types differ from outside (lodging-models spec):
- Chalet: a single timber house on a stone base with a steep (40 deg) gable to the front, a full-width balcony on
  the upper level (a second one in the Large gable), a railed outdoor deck with a table and benches in front, tall
  dark-framed windows and a chimney.
- Guesthouse: a cream plastered house with green painted shutters on every window, red/pink/yellow flower boxes
  under the front and side windows, timber gables, and a green-and-brass sign (with a hanging blade sign) over
  its single door with a canopy.
- Hostel: a longer, plainer grey-clad block with a low 18 deg roof, rows of identical small windows on every
  wall, a wide glass entrance under a flat canopy with a navy sign band, a ski and snowboard rack on one side and
  a bike rack on the other.
Sizes of a type are siblings: the same parts on the catalogue footprint and number of levels.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings", "apartments"), HERE):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix  # noqa: E402

import apartment_kit as k  # noqa: E402
import lodging_kit as lk  # noqa: E402
import mogul_blender as mb  # noqa: E402

k.ROOF_MATERIAL = "MogulBuildingRoof"  # the shared snow-collecting building roof slot
ROOF, SNOW = k.ROOF, k.SNOW
COLLECTION = "Lodging"
BLEND = os.path.join(HERE, "lodging.blend")

TYPES = ("Chalet", "Guesthouse", "Hostel")
SIZES = ("Small", "Medium", "Large")
# lodging-catalogue spec: footprint width x depth (excluding roof overhangs) and levels.
TABLE = {
    ("Chalet", "Small"): (10.0, 8.0, 2), ("Chalet", "Medium"): (12.0, 9.0, 2), ("Chalet", "Large"): (14.0, 11.0, 3),
    ("Guesthouse", "Small"): (12.0, 10.0, 2), ("Guesthouse", "Medium"): (14.0, 11.0, 3),
    ("Guesthouse", "Large"): (18.0, 12.0, 3),
    ("Hostel", "Small"): (14.0, 10.0, 2), ("Hostel", "Medium"): (18.0, 12.0, 3), ("Hostel", "Large"): (24.0, 12.0, 4),
}
BUDGET = {"Small": 4000, "Medium": 6000, "Large": 8000}  # LOD0 incl. Heavy snow (lodging-models spec)
LEVEL_H = k.LEVEL_H  # 3.0 m
WALL_IN = 0.2        # side and back walls inside the footprint
OVER = 1.0           # roof overhang past the walls (spec: at most 1.2 m)
FRONT_IN = {"Chalet": {"Small": 2.4, "Medium": 2.6, "Large": 2.8}, "Guesthouse": 1.3, "Hostel": 1.7}
PITCH = {"Chalet": 40.0, "Guesthouse": 28.0, "Hostel": 18.0}
SHUTTER = "motor-green"


def name_of(kind, size):
    return f"Lodging_{kind}_{size}"


def design_id(kind, size):
    return f"{kind.lower()}.{size.lower()}"


NAMES = [name_of(t, s) for t in TYPES for s in SIZES]


def walls_of(kind, size):
    W, D, n = TABLE[(kind, size)]
    fi = FRONT_IN[kind][size] if isinstance(FRONT_IN[kind], dict) else FRONT_IN[kind]
    return dict(W=W, D=D, n=n, x0=-W / 2 + WALL_IN, x1=W / 2 - WALL_IN, yf=-D / 2 + fi, yb=D / 2 - WALL_IN,
                eave=n * LEVEL_H)


def spread(a0, a1, step, margin=0.9):
    """Evenly spaced centres between a0 and a1, about `step` apart, keeping `margin` from both ends."""
    n = max(1, int((a1 - a0 - 2 * margin) / step) + 1)
    if n == 1:
        return [(a0 + a1) / 2]
    return [a0 + margin + i * (a1 - a0 - 2 * margin) / (n - 1) for i in range(n)]


def roof_z(ridge, pitch, d):
    """Top of the roof slab at distance d from the ridge line."""
    return ridge + k.ROOF_T - d * math.tan(math.radians(pitch))


# --- chalet ----------------------------------------------------------------------------------------------------


def chalet(size, lod):
    detail = lod == 0
    w = walls_of("Chalet", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    bm, tags = bmesh.new(), {}
    rails, feat = [], {"type": "chalet"}
    pitch = PITCH["Chalet"]

    lk.floor_slab(bm, tags, W, D, yf, "stone", "deck-timber", detail)
    # walls: stone base band, timber storeys with dark floor bands and corner posts
    k.box(bm, tags, (x0, yf, 0.0), (x1, yb, eave), "timber")
    k.box(bm, tags, (x0 - 0.04, yf - 0.04, 0.0), (x1 + 0.04, yb + 0.04, 0.8), "stone", top="rock-dark")
    if detail:
        for i in range(1, n):
            k.box(bm, tags, (x0 - 0.06, yf - 0.06, i * LEVEL_H - 0.18), (x1 + 0.06, yb + 0.06, i * LEVEL_H), "timber-dark")
        for x in (x0, x1):
            for y in (yf, yb):
                k.box(bm, tags, (x - 0.13, y - 0.13, 0.8), (x + 0.13, y + 0.13, eave), "timber-dark")

    # steep gable to the front: ridge along Y
    span, length, cy = x1 - x0, yb - yf, (yf + yb) / 2
    roof = dict(cx=0.0, cy=cy, length=length, span=span, eave_z=eave, along="y", pitch=pitch, over_side=OVER,
                over_gable=OVER)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a, sw in ((-length / 2, "timber"), (length / 2, "timber")):
        k.gable_wall(bm, tags, 0.0, cy, a, span, eave, ridge, "y", swatch=sw)
    if detail:
        k.PITCH = pitch
        k.rafter_ends(bm, tags, length, span, eave, "y", over_side=OVER, cx=0.0, cy=cy)
        k.PITCH = 25.0
        # front gable: tie beam at the eave and a king post up to the ridge
        k.box(bm, tags, (x0 - 0.1, yf - 0.25, eave - 0.1), (x1 + 0.1, yf - 0.05, eave + 0.15), "timber-dark")
        k.box(bm, tags, (-0.1, yf - 0.25, eave + 0.15), (0.1, yf - 0.05, ridge - 0.1), "timber-dark")
    # gable window(s) under the ridge
    gz = eave + (ridge - eave) * 0.35
    gw = min(2.2, span * 0.22)
    for gx in ((-gw / 2 - 0.25, gw / 2 + 0.25) if detail else (0.0,)):
        lk.chalet_window(bm, tags, "front", yf - 0.1, gx, gz, gw if detail else 2 * gw + 0.5, (ridge - eave) * 0.35, detail)
        if not detail:
            break

    # deck in front, balcony above it over the full width (Large: a second balcony in level 3)
    rails += lk.deck(bm, tags, W, -D / 2, yf, detail)
    feat["deck m"] = round(yf + D / 2, 1)
    depth = min(1.6, (yf + D / 2) - 0.6)
    rails.append(k.balcony(bm, tags, "front", yf, 0.0, span / 2 - 0.05, LEVEL_H, depth=depth, detail=detail))
    feat["balconies"] = 1
    if n >= 3:
        rails.append(k.balcony(bm, tags, "front", yf, 0.0, span / 2 - 1.4, 2 * LEVEL_H, depth=1.2, detail=detail))
        feat["balconies"] = 2
    feat["balcony m"] = f"{span - 0.1:.1f} x {depth:.1f}"

    # front: door and windows on the ground floor, balcony doors above
    k.door(bm, tags, "front", yf, -span / 4 - 0.3, 0.0, w=1.1, h=2.2, canopy=False, detail=detail)
    for x in (0.6, span / 4 + 0.6) if size != "Small" else (span / 4 + 0.2,):
        lk.chalet_window(bm, tags, "front", yf, x, 1.6, 1.3, 1.4, detail)
    for i in range(1, n):
        for x in spread(x0, x1, 2.6, 1.3):
            lk.chalet_window(bm, tags, "front", yf, x, i * LEVEL_H + 1.25, 1.2, 2.2, detail)
    # sides and back
    for i in range(n):
        zc = i * LEVEL_H + 1.6
        for side, pos in (("left", x0), ("right", x1)):
            for y in spread(yf, yb, 2.8, 1.2):
                lk.chalet_window(bm, tags, side, pos, y, zc, 1.1, 1.3, detail)
        for x in spread(x0, x1, 3.0, 1.4):
            lk.chalet_window(bm, tags, "back", yb, x, zc, 1.1, 1.3, detail)
    # chimney through the right slope (the fireplace)
    cxm, cym = span / 4, yb - 1.6
    k.chimney(bm, tags, cxm, cym, eave - 0.5, roof_z(ridge, pitch, cxm) + 1.3, detail=detail)
    feat["pitch deg"] = pitch

    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    for seg in rails:
        k.snow_roll(cap, cap_tags, seg, lod=lod)
    return bm, tags, cap, cap_tags, roof, feat


# --- guesthouse ------------------------------------------------------------------------------------------------


def guesthouse(size, lod):
    detail = lod == 0
    w = walls_of("Guesthouse", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    bm, tags = bmesh.new(), {}
    feat = {"type": "guesthouse"}
    pitch = PITCH["Guesthouse"]

    lk.floor_slab(bm, tags, W, D, yf, "stone", "stone", detail)
    k.box(bm, tags, (x0, yf, 0.0), (x1, yb, eave), "plaster")
    k.box(bm, tags, (x0 - 0.04, yf - 0.04, 0.0), (x1 + 0.04, yb + 0.04, 0.55), "stone", top="rock-dark")
    if detail:  # corner quoins
        for x, sx in ((x0, 1), (x1, -1)):
            for y, sy in ((yf, 1), (yb, -1)):
                for i in range(int((eave - 0.6) / 0.6)):
                    z = 0.6 + i * 0.6
                    lx = 0.55 if i % 2 == 0 else 0.3
                    ly = 0.3 if i % 2 == 0 else 0.55
                    k.box(bm, tags, (x - sx * 0.03, y - sy * 0.03, z), (x + sx * lx, y + sy * ly, z + 0.5), "stone")

    span, length, cy = yb - yf, x1 - x0, (yf + yb) / 2
    roof = dict(cx=0.0, cy=cy, length=length, span=span, eave_z=eave, along="x", pitch=pitch, over_side=OVER,
                over_gable=OVER)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, cy, a, span, eave, ridge, "x", swatch="timber")
    if detail:
        k.PITCH = pitch
        k.rafter_ends(bm, tags, length, span, eave, "x", over_side=OVER, cx=0.0, cy=cy)
        k.PITCH = 25.0

    # single entrance in the middle: door with a canopy, the sign over it, a hanging blade sign beside it
    k.door(bm, tags, "front", yf, 0.0, 0.0, w=1.3, h=2.3, canopy=detail, detail=detail)
    if not detail:
        k.wall_slab(bm, tags, "front", yf, 0.0, 1.1, 2.55, 2.7, 0.0, 1.0, "timber-dark", top=ROOF)
    lk.guesthouse_sign(bm, tags, yf, 0.0, 3.12, 1.3, 0.28, detail, blade_x=1.75)
    feat["sign"] = "over door + blade"
    shutters = boxes = 0
    xs = spread(x0, x1, 2.4, 1.2)
    for i in range(n):
        zc = i * LEVEL_H + 1.6
        for x in xs:
            if i == 0 and abs(x) < 1.6:
                continue  # the door
            lk.shutter_window(bm, tags, "front", yf, x, zc, 1.0, 1.3, SHUTTER, detail)
            lk.flower_box(bm, tags, "front", yf, x, zc - 0.75, 1.3, detail, seed=int(x * 3) + i)
            shutters += 1
            boxes += 1
        for x in spread(x0, x1, 3.0, 1.4):
            lk.shutter_window(bm, tags, "back", yb, x, zc, 1.0, 1.3, SHUTTER, detail, lod1_shutters=False)
            shutters += 1
        for side, pos in (("left", x0), ("right", x1)):
            for y in spread(yf, yb, 3.2, 1.4):
                lk.shutter_window(bm, tags, side, pos, y, zc, 0.9, 1.2, SHUTTER, detail, lod1_shutters=False)
                shutters += 1
                if i == n - 1:
                    lk.flower_box(bm, tags, side, pos, y, zc - 0.7, 1.15, detail, seed=i, depth=0.2)
                    boxes += 1
    # gable windows (timber gables)
    for side, pos in (("left", x0), ("right", x1)):
        lk.shutter_window(bm, tags, side, pos, cy, eave + (ridge - eave) * 0.4, 0.7, 0.9, SHUTTER, detail,
                          lod1_shutters=False)
    if detail:  # potted shrubs either side of the door and a bench
        for x in (-1.25, 1.25):
            k.box(bm, tags, (x - 0.25, yf - 0.7, 0.0), (x + 0.25, yf - 0.2, 0.45), "copper")
            k.box(bm, tags, (x - 0.3, yf - 0.75, 0.45), (x + 0.3, yf - 0.15, 1.05), "pine-light", top=ROOF)
        bx = -length / 4 - 1.0
        k.box(bm, tags, (bx - 0.9, yf - 0.55, 0.42), (bx + 0.9, yf - 0.15, 0.48), "timber", top=ROOF)
        for sx in (-1, 1):
            k.box(bm, tags, (bx + sx * 0.75 - 0.05, yf - 0.5, 0.0), (bx + sx * 0.75 + 0.05, yf - 0.2, 0.42), "timber-dark")
    feat["shuttered windows"] = shutters
    feat["flower boxes"] = boxes

    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    k.box(cap, cap_tags, (-1.05, yf - 0.95, 2.70), (1.05, yf - 0.05, 2.98), SNOW)  # canopy snow
    return bm, tags, cap, cap_tags, roof, feat


# --- hostel ----------------------------------------------------------------------------------------------------


def hostel(size, lod):
    detail = lod == 0
    w = walls_of("Hostel", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    bm, tags = bmesh.new(), {}
    feat = {"type": "hostel"}
    pitch = PITCH["Hostel"]

    lk.floor_slab(bm, tags, W, D, yf, "concrete", "concrete", detail)
    k.box(bm, tags, (x0, yf, 0.0), (x1, yb, LEVEL_H), "concrete")
    k.box(bm, tags, (x0, yf, LEVEL_H), (x1, yb, eave), "cladding")
    if detail:
        for i in range(1, n):
            k.box(bm, tags, (x0 - 0.05, yf - 0.05, i * LEVEL_H - 0.12), (x1 + 0.05, yb + 0.05, i * LEVEL_H + 0.02),
                  "detachable-steel")
        k.box(bm, tags, (x0 - 0.05, yf - 0.05, eave - 0.3), (x1 + 0.05, yb + 0.05, eave), "detachable-steel")

    span, length, cy = yb - yf, x1 - x0, (yf + yb) / 2
    roof = dict(cx=0.0, cy=cy, length=length, span=span, eave_z=eave, along="x", pitch=pitch, over_side=OVER,
                over_gable=OVER)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, cy, a, span, eave, ridge, "x", swatch="cladding")

    # wide entrance: glass double doors, flat canopy on two posts, the sign band above
    ew = 3.2
    k.wall_slab(bm, tags, "front", yf, 0.0, ew / 2 + 0.12, 0.0, 2.62, 0.0, 0.05, "detachable-steel")
    k.wall_slab(bm, tags, "front", yf, 0.0, ew / 2, 0.0, 2.5, 0.05, 0.07, "glass")
    if detail:
        for x in (-ew / 4, 0.0, ew / 4):
            k.wall_slab(bm, tags, "front", yf, x, 0.04, 0.0, 2.5, 0.07, 0.09, "detachable-steel")
    cd = FRONT_IN["Hostel"] - 0.25
    k.box(bm, tags, (-ew / 2 - 0.8, yf - cd, 2.85), (ew / 2 + 0.8, yf, 3.05), "lift-orange", top=ROOF)
    for x in (-ew / 2 - 0.6, ew / 2 + 0.6):
        k.box(bm, tags, (x - 0.07, yf - cd + 0.05, 0.0), (x + 0.07, yf - cd + 0.19, 2.85), "detachable-steel")
    lk.hostel_sign(bm, tags, yf, 0.0, 3.5, ew / 2 + 0.9, 0.3, detail)
    feat["entrance m"] = ew

    # ski and snowboard rack right of the entrance, bike rack left of it
    rack0, rack1 = ew / 2 + 1.2, min(x1 - 0.4, ew / 2 + 1.2 + (3.4 if size == "Small" else 4.6))
    lk.ski_rack(bm, tags, rack0, rack1, yf, detail)
    bikes = 2 if size == "Small" else 3
    bx = [-(ew / 2 + 1.9) - i * 1.85 for i in range(bikes)]
    rail_y = yf - 0.55
    k.box(bm, tags, (bx[-1] - 0.9, rail_y - 0.04, 0.55), (bx[0] + 0.9, rail_y + 0.04, 0.62), "detachable-steel")
    for x in (bx[-1] - 0.9, bx[0] + 0.9):
        k.box(bm, tags, (x - 0.04, rail_y - 0.04, 0.0), (x + 0.04, rail_y + 0.04, 0.62), "detachable-steel")
    for i, x in enumerate(bx):
        lk.bike(bm, tags, x, rail_y - 0.12, ("rental-blue", "signal-red", "lime")[i % 3], detail)
    feat["rack"] = f"skis {rack1 - rack0:.1f} m + {bikes} bikes"

    # rows of identical small windows on every wall
    count = 0
    xs = spread(x0, x1, 1.9, 0.9)
    for i in range(n):
        zc = i * LEVEL_H + 1.65
        for x in xs:
            if i == 0 and (abs(x) < ew / 2 + 0.9 or rack0 - 0.5 < x < rack1 + 0.5 or bx[-1] - 1.0 < x < bx[0] + 1.0):
                continue
            lk.small_window(bm, tags, "front", yf, x, zc, 0.9, 1.0, detail)
            count += 1
        for x in xs:
            lk.small_window(bm, tags, "back", yb, x, zc, 0.9, 1.0, detail)
            count += 1
        for side, pos in (("left", x0), ("right", x1)):
            for y in spread(yf, yb, 1.9, 1.0):
                lk.small_window(bm, tags, side, pos, y, zc, 0.9, 1.0, detail)
                count += 1
    feat["small windows 0.9x1.0"] = count

    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    k.box(cap, cap_tags, (-ew / 2 - 0.75, yf - cd + 0.05, 3.05), (ew / 2 + 0.75, yf - 0.05, 3.33), SNOW)
    return bm, tags, cap, cap_tags, roof, feat


MAKERS = {"Chalet": chalet, "Guesthouse": guesthouse, "Hostel": hostel}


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


GRID_X = {"Small": -26.0, "Medium": 0.0, "Large": 30.0}
GRID_Y = {"Chalet": 0.0, "Guesthouse": 34.0, "Hostel": 68.0}
FEATURES, ROOFS = {}, {}


def build_all():
    col = collection()
    for kind in TYPES:
        for size in SIZES:
            name = name_of(kind, size)
            root = k.empty(name, col)
            for lod in (0, 1):
                bm, tags, cap, cap_tags, roof, feat = MAKERS[kind](size, lod)
                if lod == 0:
                    FEATURES[name], ROOFS[name] = feat, roof
                k.finish(f"{name}_LOD{lod}", bm, tags, root, col)
                k.finish(f"{name}_SnowCap_LOD{lod}", cap, cap_tags, root, col)
            root.location = (GRID_X[size], GRID_Y[kind], 0.0)
    show(0, heavy=False)


def show(lod=0, heavy=False, only=None):
    for o in collection().objects:
        if o.type == "MESH":
            root = o.parent.name if o.parent else ""
            visible = (o.name.endswith(f"_LOD{lod}") and (heavy or "_SnowCap_" not in o.name)
                       and (only is None or root in only))
            o.hide_set(not visible)
            o.hide_render = not visible


def _verts(obj, keep=None):
    me = obj.data
    return [me.vertices[i].co for p in me.polygons if keep is None or keep(p) for i in p.vertices]


def _box(pts):
    return [min(v[i] for v in pts) for i in range(3)], [max(v[i] for v in pts) for i in range(3)]


def report():
    lines, ok = [], True
    for kind in TYPES:
        for size in SIZES:
            name = name_of(kind, size)
            W, D, n = TABLE[(kind, size)]
            w = walls_of(kind, size)
            body0, body1 = bpy.data.objects[f"{name}_LOD0"], bpy.data.objects[f"{name}_LOD1"]
            cap0, cap1 = bpy.data.objects[f"{name}_SnowCap_LOD0"], bpy.data.objects[f"{name}_SnowCap_LOD1"]
            t0 = mb.triangles(body0) + mb.triangles(cap0)
            t1 = mb.triangles(body1) + mb.triangles(cap1)
            budget = BUDGET[size]
            roof = ROOFS[name]
            slope = math.tan(math.radians(roof["pitch"]))

            def main_roof(p):
                return p.material_index == 1 and 0.3 < p.normal.z < 0.98 and p.area > 4.0

            rlo, rhi = _box(_verts(body0, main_roof))
            overhang = max(w["x0"] - rlo[0], rhi[0] - w["x1"], w["yf"] - rlo[1], rhi[1] - w["yb"])
            side_over = OVER
            eave = rlo[2] - k.ROOF_T + side_over * slope  # top of the slab at the edge, less its thickness, up to the wall
            level_h = eave / n
            pitch = math.degrees(math.acos(max(p.normal.z for p in body0.data.polygons if main_roof(p))))
            # walls (and everything below the eave zone) inside the footprint; all geometry within footprint + 1.2
            low = [v for o in (body0, body1) for v in _verts(o) if v.z < eave - 1.2]
            llo, lhi = _box(low)
            walls_fit = llo[0] >= -W / 2 - 1e-3 and lhi[0] <= W / 2 + 1e-3 and llo[1] >= -D / 2 - 1e-3 and lhi[1] <= D / 2 + 1e-3
            alo, ahi = _box([v for o in (body0, body1, cap0, cap1) for v in _verts(o)])
            reach = max(-W / 2 - alo[0], ahi[0] - W / 2, -D / 2 - alo[1], ahi[1] - D / 2)
            mats = sorted({m.name for o in (body0, body1, cap0, cap1) for m in o.data.materials})
            mats_ok = set(mats) <= {"MogulPalette", "MogulBuildingRoof"}
            levels_ok = 2.8 - 1e-3 <= level_h <= 3.2 + 1e-3
            good = (walls_fit and overhang <= 1.2 + 1e-3 and reach <= 1.2 + 1e-3 and levels_ok and t0 <= budget
                    and t1 <= 0.3 * budget and mats_ok)
            ok &= good
            feat = ", ".join(f"{a} {b}" for a, b in FEATURES[name].items() if a != "type")
            lines.append(
                f"{name:24s} {design_id(kind, size):18s} footprint {W:.0f}x{D:.0f}  walls {w['x1'] - w['x0']:.1f}x"
                f"{w['yb'] - w['yf']:.1f} (front wall {w['yf'] + D / 2:.1f} m back)  {'fit' if walls_fit else f"OUTSIDE {llo[0]:.2f}..{lhi[0]:.2f} {llo[1]:.2f}..{lhi[1]:.2f}"}"
                f"  roof overhang {overhang:.2f} m  reach past footprint incl. Heavy cap {reach:.2f} m"
                f"  levels {n} x {level_h:.2f} m  pitch {pitch:.0f} deg  ridge {ahi[2]:.2f} m"
                f"  tris LOD0 {t0} (cap {mb.triangles(cap0)}) / {budget}  LOD1 {t1} / {int(0.3 * budget)}"
                f" ({t1 / budget:.0%})  materials {'+'.join(mats)}  [{feat}]  {'ok' if good else 'FAIL'}")
    lines.append("ALL OK" if ok else "SOME FAIL")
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
            paths.append(mb.export_fbx(name, os.path.join("Buildings", "Lodging")))
        finally:
            for me in meshes:
                me.transform(turn)
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


def place(layout):
    """Moves roots: {name: (x, y)}; unnamed roots go back to the grid."""
    for kind in TYPES:
        for size in SIZES:
            name = name_of(kind, size)
            x, y = layout.get(name, (GRID_X[size], GRID_Y[kind]))
            bpy.data.objects[name].location = (x, y, 0.0)


def row(names, gap=8.0, extra=()):
    """x centres for buildings in a row along X with `gap` m between footprints, centred on 0; `extra` are widths
    of further buildings after them (e.g. an apartment for comparison)."""
    widths = [TABLE[tuple(n.split("_")[1:])][0] for n in names] + list(extra)
    total = sum(widths) + gap * (len(widths) - 1)
    xs, x = [], -total / 2
    for w in widths:
        xs.append(x + w / 2)
        x += w + gap
    return xs


def append_apartment(x, y):
    path = os.path.join(ART, "buildings", "apartments", "apartments.blend")
    root_name = "Apartment_Large_Regular"
    if not os.path.exists(path):
        return None
    col = collection("LodgingReviewNeighbours")
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [o for o in src.objects if o == root_name or o.startswith(root_name + "_")]
    for o in dst.objects:
        if o is None:
            continue
        col.objects.link(o)
        if o.name == root_name or o.parent is None:
            o.location = (x, y, 0.0)
        if o.type == "MESH":
            o.hide_render = not o.name.endswith("_LOD0") or "_SnowCap_" in o.name
            o.hide_set(o.hide_render)
            for m in o.data.materials:
                if m is not None and "Roof" in m.name:
                    bsdf = next(nd for nd in m.node_tree.nodes if nd.type == "BSDF_PRINCIPLED")
                    bsdf.inputs["Base Color"].default_value = (0.92, 0.95, 1.0, 1.0)
    return col


def remove_neighbours():
    col = bpy.data.collections.get("LodgingReviewNeighbours")
    if col is None:
        return
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def game_camera(path, c, distance=150.0, resolution=(1920, 1080), crop=(0.3, 0.7, 0.4, 0.62)):
    """Default game camera: pitch 42 degrees, vertical FOV 60 degrees, looking along +Y at the fronts."""
    pitch = math.radians(42)
    cam = bpy.data.objects.get("ReviewCamera")
    if cam is None:
        cam = bpy.data.objects.new("ReviewCamera", bpy.data.cameras.new("ReviewCamera"))
        bpy.context.scene.collection.objects.link(cam)
    cam.data.sensor_fit = "VERTICAL"
    cam.data.sensor_height = 36.0
    lens = 18 / math.tan(math.radians(30))  # 60 degrees vertical
    eye = (c[0], c[1] - distance * math.cos(pitch), c[2] + distance * math.sin(pitch))
    scene = bpy.context.scene
    try:
        out = [k.render_review(path, eye, c, lens=lens, resolution=resolution)]
        if crop:  # the same frame cut to the middle at native pixels: what a 1080p player sees, enlarged by nothing
            x0, x1, y0, y1 = crop
            scene.render.use_border, scene.render.use_crop_to_border = True, True
            scene.render.border_min_x, scene.render.border_max_x = x0, x1
            scene.render.border_min_y, scene.render.border_max_y = y0, y1
            out.append(k.render_review(path.replace(".png", "_crop.png"), eye, c, lens=lens, resolution=resolution))
        return out
    finally:
        cam.data.sensor_fit = "AUTO"
        scene.render.use_border = scene.render.use_crop_to_border = False


def render_reviews():
    k.review_stage(size=600.0)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    cam = bpy.data.objects.get("ReviewCamera")
    out = []
    k.set_roof_look(True)  # Moderate look: white roofs
    # one review per type: Small, Medium, Large side by side, angled front view, LOD0, Moderate
    for kind in TYPES:
        names = [name_of(kind, s) for s in SIZES]
        xs = row(names, gap=10.0)
        place({n: (x, 0.0) for n, x in zip(names, xs)})
        span = xs[-1] - xs[0] + 20.0
        show(0, heavy=False, only=names)
        out.append(k.render_review(os.path.join(HERE, f"{kind.lower()}_review.png"), (-0.25 * span, -(0.95 * span), 0.4 * span), (0.0, 0.0, 4.0),
                                   lens=30, resolution=(2000, 1000)))
    # all nine with Heavy snow, grid seen from the front-left
    place({})
    show(0, heavy=True)
    out.append(k.render_review(os.path.join(HERE, "lodging_heavy.png"), (-60.0, -70.0, 60.0), (0.0, 34.0, 3.0),
                               lens=30, resolution=(2000, 1200)))
    # all nine, back view, None look (slate roofs)
    k.roof_material()
    show(0, heavy=False)
    out.append(k.render_review(os.path.join(HERE, "lodging_back_none.png"), (40.0, 140.0, 50.0), (0.0, 34.0, 3.0),
                               lens=30, resolution=(2000, 1200)))
    # LOD1 of all nine
    k.set_roof_look(True)
    show(1, heavy=False)
    out.append(k.render_review(os.path.join(HERE, "lodging_lod1.png"), (-60.0, -70.0, 60.0), (0.0, 34.0, 3.0),
                               lens=30, resolution=(2000, 1200)))
    # side by side at the default game camera, 150 m: Medium chalet, guesthouse, hostel
    mids = [name_of(t, "Medium") for t in TYPES]
    xs = row(mids)
    place({n: (x, 0.0) for n, x in zip(mids, xs)})
    show(0, heavy=False, only=mids)
    out += game_camera(os.path.join(HERE, "side_by_side_game_camera_150m.png"), (0.0, 0.0, 3.0))
    # the same with a Large apartment block for comparison
    xa = row(mids, extra=(15.0,))
    place({n: (x, 0.0) for n, x in zip(mids, xa)})
    append_apartment(xa[-1], 0.0)
    out += game_camera(os.path.join(HERE, "side_by_side_with_apartment_150m.png"), (0.0, 0.0, 3.0))
    place({n: (x, 0.0) for n, x in zip(mids, xs)})
    remove_neighbours()
    # the three Medium designs close up from the front
    out.append(k.render_review(os.path.join(HERE, "side_by_side_front.png"), (0.0, -60.0, 8.0), (0.0, 0.0, 5.0),
                               lens=30, resolution=(2000, 800)))
    k.roof_material()
    place({})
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
