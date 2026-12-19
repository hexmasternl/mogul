"""The nine lodging designs at the look-and-feel detail level (game-art-detail-lodging; lodging-models spec), built
from the shared building parts (`building_parts`, as `k`) and the lodging parts (`lodging_kit`, as `lk`) on the
detail kit, with the report, the review renders and the FBX export.

Headless (rebuilds lodging.blend and report.txt; FBX into game/Assets/Mogul/Content/Models/Buildings/Lodging/):
    blender -b --factory-startup --python art/blender/buildings/lodging/build_lodging.py
        [-- --only Chalet_Medium,Hostel_Large --no-bake --no-export --no-save --render close,game,review]

Frame while building (as the apartments): X = width, Y = depth with the FRONT (entrance, terrace) at -Y, Z up; the
pivot is the footprint centre on the floor. The floor slab fills the footprint (z -0.3..0); the poles under it come
from the placement result in Unity. The side and back walls stand 0.2 m inside the footprint, the front wall further
back behind the entrance zone. Each level is 3.0 m; roofs overhang the walls 1.0 m. The finished bmesh is turned
180 degrees about Z before `mb.finish`, so the front faces Unity +Z.

Each design is an empty "Lodging_<Type>_<Size>" with the children
    Lodging_<Type>_<Size>_LOD0 / _LOD1                body (MogulDetail_* + MogulDetailRoof, roof slot first)
    Lodging_<Type>_<Size>_SnowCap_LOD0 / _LOD1        Heavy snow (roof cap, rolls, icicles), split by mb.split_snow
    Lodging_<Type>_<Size>_SnowCap_Bank<Side>_LOD0     snow banks along the walls with gaps at the entrances
The impostor is baked in Unity (LodgingPrefabBuilder).

The types (design §2): chalet = Luxurious timber house on a cut-stone plinth, 40 deg gable to the front with a big
glazed gable, carved-board balcony over a railed terrace, stone chimney, copper gutters, a hot tub on Large;
guesthouse = light plastered ground floor with painted surrounds over a roughcast plinth, timber above, green louvre
shutters, flower boxes with fir sprigs, a hanging sign and a bench by the single door, 28 deg roof; hostel = longer
plain plaster block with painted panels and steel joint bands, rows of identical small windows, metal balconies on
the upper front floors, a 3.2 m double entrance under an orange canopy, bike and ski racks, a noticeboard and bins,
18 deg roof.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings"), os.path.join(ART, "buildings", "apartments"), HERE):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import building_parts as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import lodging_kit as lk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "Lodging"
BLEND = os.path.join(HERE, "lodging.blend")
SUBFOLDER = os.path.join("Buildings", "Lodging")

TYPES = ("Chalet", "Guesthouse", "Hostel")
SIZES = ("Small", "Medium", "Large")
# lodging-catalogue spec: footprint width x depth (excluding roof overhangs) and levels.
TABLE = {
    ("Chalet", "Small"): (10.0, 8.0, 2), ("Chalet", "Medium"): (12.0, 9.0, 2), ("Chalet", "Large"): (14.0, 11.0, 3),
    ("Guesthouse", "Small"): (12.0, 10.0, 2), ("Guesthouse", "Medium"): (14.0, 11.0, 3),
    ("Guesthouse", "Large"): (18.0, 12.0, 3),
    ("Hostel", "Small"): (14.0, 10.0, 2), ("Hostel", "Medium"): (18.0, 12.0, 3), ("Hostel", "Large"): (24.0, 12.0, 4),
}
LOD1_SHARE = 0.3
LEVEL_H = k.LEVEL_H  # 3.0 m
WALL_IN = 0.2        # side and back walls inside the footprint
OVER = 1.0           # roof overhang past the walls (spec: reach incl. the Heavy lip at most 1.2 m)
FRONT_IN = {"Chalet": {"Small": 2.4, "Medium": 2.6, "Large": 2.8}, "Guesthouse": 1.3, "Hostel": 1.7}
PITCH = {"Chalet": 40.0, "Guesthouse": 28.0, "Hostel": 18.0}
LEAN = {"Chalet": "warm", "Guesthouse": "default", "Hostel": "neutral"}   # night-look warmth per type (design §4)
BANK = "{}_SnowCap_Bank{}_LOD0"


def name_of(kind, size):
    return f"Lodging_{kind}_{size}"


def design_id(kind, size):
    return f"{kind.lower()}.{size.lower()}"


def element_of(size):
    return f"lodging-{size.lower()}"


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


def slab(b, W, D, top, yf):
    """The floor slab over the whole footprint (z -0.3..0); its top is only drawn in front of the walls: the entrance
    zone, which collects snow (the part under the building is never seen)."""
    dk.gbox(b.bm, (-W / 2, -D / 2, -0.3), (W / 2, D / 2, 0.0), ("concrete", "plaster"), step=None, skip=("+z",))
    dk._poly(b.bm, [(-W / 2, -D / 2, 0.0), (W / 2, -D / 2, 0.0), (W / 2, yf, 0.0), (-W / 2, yf, 0.0)], top, k.UP)


def prop(b, kind, side, pos, a, d=0.15, z=0.0, **kw):
    """A dk.props prop with its back on a wall (LOD0), recorded for the report."""
    if not b.detail:
        return
    c = k.P(side, pos, a, 0.0, d + 0.3)
    lk.record(b, kind.replace("_", " "), c.x, c.y)
    if kind == "firewood":
        k.firewood(b, side, pos, a, z=z, d=d, **kw)
    else:
        k.prop(b, kind, side, pos, a, z=z, d=d, **kw)


def trimmed(b):
    """The §8.9 trims on every lodging design (design §5): icicles on half the eave length, a 1.5 m wall grid."""
    b.icicle_share, b.grid_step = 0.5, 1.5
    return b


def stone_chimney(b, x, y, z0, ridge):
    """building_parts.chimney with a cut-stone stack (chalets, design §2)."""
    saved = k.CHIMNEY
    k.CHIMNEY = k.CUT_STONE
    try:
        k.chimney(b, x, y, z0, ridge)
    finally:
        k.CHIMNEY = saved


# --- chalet ----------------------------------------------------------------------------------------------------


def chalet(size, lod):
    w = walls_of("Chalet", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    b = trimmed(k.Build(lod))
    b.carved_spacing = 0.28                       # wider carved boards (design §5 cut; still the diamond row)
    if size == "Small":
        b.carved_spacing = 0.32
    pitch = PITCH["Chalet"]
    span, length, cy = x1 - x0, yb - yf, (yf + yb) / 2
    feat = {}
    slab(b, W, D, k.DECK_TOP, yf)
    da = x0 + 2.35                                # the door, right of the ski rack
    zf = 0.3                                      # terrace and ground floor level
    ph = 0.9                                      # cut-stone plinth
    k.plinth_ring(b, x0, x1, yf, yb, 0.0, ph, tag=k.CUT_STONE, gaps={"front": [(da - 0.55, da + 0.55)]})

    ground = [0.6, span / 4 + 0.6] if size != "Small" else [span / 4 + 0.2]
    sides_y = spread(yf, yb, 2.8, 1.2)
    back_x = spread(x0, x1, 3.0, 1.4)
    up_x = spread(x0, x1, 2.6, 1.3)
    for i in range(n):
        z0, z1 = i * LEVEL_H, (i + 1) * LEVEL_H
        ops = {"left": [], "right": [], "back": [], "front": []}
        wins = []
        if i == 0:
            ops["front"].append((da, 1.1, zf + 0.15, zf + 2.35))
            wins += [("front", yf, x, 1.0, 1.3, 1.4, False) for x in ground]
        else:   # tall balcony windows on the upper front
            wins += [("front", yf, x, z0 + 0.15, 1.2, 2.1, False) for x in up_x]
        sill = max(z0 + 0.95, ph + 0.1)
        for side, pos in (("left", x0), ("right", x1)):
            wins += [(side, pos, y, sill, 1.2, 1.5, False) for y in sides_y]
        wins += [("back", yb, x, sill, 1.1, 1.4, False) for x in back_x]
        for side, pos, a, s, ww, hh, sh in wins:
            ops[side].append((a, ww, s, s + hh))
        zw0 = ph if i == 0 else z0
        k.storey(b, x0, x1, yf, yb, zw0, z1, ops, k.PLANKS)
        k.corners(b, x0, x1, yf, yb, zw0, z1)
        if i < n - 1:
            k.band(b, x0, x1, yf, yb, z1 - 0.16)
        for side, pos, a, s, ww, hh, sh in wins:
            if side == "front":   # the show side gets the full kit window; sides and back the lean one (design §5)
                k.window(b, side, pos, a, s, ww, hh, shutters=sh, roll_profile=1 if i else None)
            else:
                lk.small_window(b, side, pos, a, s, ww, hh, shutters=sh, mullion=True)
    feat["windows"] = "gable glazing + tall upper windows"

    # terrace, door, lanterns
    lk.terrace(b, -W / 2 + 0.1, W / 2 - 0.1, -D / 2 + 0.05, yf, (da - 0.7, da + 0.7))
    k.door(b, "front", yf, da, zf + 0.15, 1.1, 2.2, ground=zf, canopy=False, lamp=1, step=True, gap=False)
    la = (ground[0] + 1.35) if size != "Small" else 0.6      # the extra terrace lantern between the windows
    seed = dk.lantern(b.bm, "front", yf, la, z=zf + 1.85, lod=lod)
    dk.light_pool(b.bm, k.P("front", yf, la, zf, 1.1), k.POOL_R, seed, lod=lod)
    feat["lanterns"] = 2

    # balcony over the terrace (carved boards), Large a second one in the gable level
    depth = min(1.6, (yf + D / 2) - 0.6)
    clear = [(da - 0.9, da + 0.9)] + [(x - 0.8, x + 0.8) for x in ground]
    k.balcony(b, "front", yf, x0 + 0.3, x1 - 0.3, LEVEL_H, depth=depth, carved=True, clear=clear)
    if n >= 3:
        k.balcony(b, "front", yf, -span / 2 + 1.4, span / 2 - 1.4, 2 * LEVEL_H, depth=1.2, carved=True,
                  clear=[(x - 0.8, x + 0.8) for x in up_x])
    feat["balconies"] = 2 if n >= 3 else 1

    # roof: steep gable to the front, copper gutters; glazed front gable, boarded back gable
    ridge = k.roof(b, 0.0, cy, length, span, eave, along="y", pitch=pitch, over_side=OVER, over_gable=OVER, seed=1,
                   metal=k.COPPER)
    t = math.tan(math.radians(pitch))
    gw = 1.1 * max(2, round(span * 0.45 / 1.1))
    gz0 = eave + 0.3
    gz1 = eave + (span / 2 - gw / 2) * t - 0.2
    k.gable(b, "front", yf, x0, x1, eave, pitch=pitch, window=None, extra=[(0.0, gw, gz0, gz1)])
    lk.glazed_gable(b, "front", yf, 0.0, gw, gz0, gz1)
    k.gable(b, "back", yb, x0, x1, eave, pitch=pitch, window=(0.9, 1.0), sill=0.6)
    stone_chimney(b, span / 4, yb - 1.6, eave - 0.5, ridge - (span / 4) * t)
    feat["gable glazing m"] = f"{gw:.1f} x {gz1 - gz0:.1f}"

    # props on the terrace: ski rack left of the door, firewood at the right end, sledge or (Large) the hot tub
    prop(b, "ski_rack", "front", yf, x0 + 1.0, d=0.1, z=zf, seed=size == "Large")
    prop(b, "firewood", "front", yf, x1 - 0.8, d=0.1, z=zf, length=1.2)
    if size == "Large":
        lk.hot_tub(b, 3.0, yf - 1.4, zf, r=0.95)
    else:
        prop(b, "sledge", "front", yf, da + 1.6, d=0.05, z=zf)
    banks = k.snow(b, footprint=(x0, x1, yf, yb), bank_sides=("back", "left", "right"))
    return b, banks, feat, dict(eave=eave, n=n)


# --- guesthouse ------------------------------------------------------------------------------------------------


RACK_A = {"Small": 2.6, "Medium": 4.2, "Large": 3.8}


def guesthouse(size, lod):
    w = walls_of("Guesthouse", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    b = trimmed(k.Build(lod))
    pitch = PITCH["Guesthouse"]
    span, length, cy = yb - yf, x1 - x0, (yf + yb) / 2
    feat = {}
    slab(b, W, D, ("stone", "plain", True), yf)
    ph = 0.5
    dw, dh, dz = 1.3, 2.3, k.FLOOR_Z
    k.plinth_ring(b, x0, x1, yf, yb, 0.0, ph, gaps={"front": [(-dw / 2, dw / 2)]})

    xs = spread(x0, x1, 2.4, 1.2)
    back_x = spread(x0, x1, 3.6, 1.4)
    side_y = spread(yf, yb, 3.6, 1.6)
    boxes = shut = 0
    for i in range(n):
        z0, z1 = i * LEVEL_H, (i + 1) * LEVEL_H
        sill = z0 + 0.95
        wins = [("front", yf, x, 1.0, 1.3, True) for x in xs if not (i == 0 and abs(x) < 1.6)]
        wins += [("back", yb, x, 1.0, 1.3, False) for x in back_x]
        wins += [(s, p, y, 0.9, 1.2, True) for s, p in (("left", x0), ("right", x1)) for y in side_y]
        ops = {}
        for side, pos, a, ww, hh, fl in wins:
            ops.setdefault(side, []).append((a, ww, sill, sill + hh))
        if i == 0:
            ops.setdefault("front", []).append((0.0, dw, dz, dz + dh))
        zw0 = ph if i == 0 else z0
        k.storey(b, x0, x1, yf, yb, zw0, z1, ops, k.PLASTER if i == 0 else k.PLANKS)
        if i > 0:
            k.corners(b, x0, x1, yf, yb, zw0, z1)
        if i < n - 1:
            k.band(b, x0, x1, yf, yb, z1 - 0.16)
        for side, pos, a, ww, hh, sh in wins:
            if side == "front":   # full kit window with flower box; sides and back lean (design §5)
                flower = n < 3 or i < n - 1   # no boxes under the eave windows of the 3-level designs
                k.window(b, side, pos, a, sill, ww, hh, shutters=True, flower=flower, seed=int(a * 3) + i,
                         roll_profile=1 if i else None)
                boxes += b.detail and flower
            else:
                lk.small_window(b, side, pos, a, sill, ww, hh, shutters=sh, mullion=True)
            shut += sh
            if i == 0 and side == "front":
                lk.surround(b, side, pos, a, sill, ww, hh)
    feat["shuttered windows"] = shut
    feat["flower boxes"] = boxes

    k.door(b, "front", yf, 0.0, dz, dw, dh, ground=0.0, canopy=True, lamp=1)
    lk.hanging_sign(b, "front", yf, 1.4, 2.75, out=0.95)
    feat["sign"] = "hanging, with lamp"

    ridge = k.roof(b, 0.0, cy, length, span, eave, along="x", pitch=pitch, over_side=OVER, over_gable=OVER, seed=2)
    for side, pos in (("left", x0), ("right", x1)):
        k.gable(b, side, pos, yf, yb, eave, pitch=pitch, window=(0.7, 0.9), sill=0.4, centre=cy)
    t = math.tan(math.radians(pitch))
    k.chimney(b, length / 4, cy + 1.3, eave - 0.5, ridge - 1.3 * t)

    prop(b, "bench", "front", yf, -1.55, d=0.1, length=1.0)
    prop(b, "ski_rack", "front", yf, RACK_A[size], d=0.1, seed=2, pairs=2)
    lk.record(b, "flower boxes", 0.0, yf - 0.2)
    b.gap("front", -2.2, -0.9)
    b.gap("front", RACK_A[size] - 1.0, RACK_A[size] + 1.0)
    banks = k.snow(b, footprint=(x0, x1, yf, yb))
    return b, banks, feat, dict(eave=eave, n=n)


# --- hostel ----------------------------------------------------------------------------------------------------


def hostel(size, lod):
    w = walls_of("Hostel", size)
    W, D, n, x0, x1, yf, yb, eave = (w[c] for c in ("W", "D", "n", "x0", "x1", "yf", "yb", "eave"))
    b = trimmed(k.Build(lod))
    pitch = PITCH["Hostel"]
    span, length, cy = yb - yf, x1 - x0, (yf + yb) / 2
    feat = {}
    slab(b, W, D, ("stone", "plain", True), yf)
    ph = 0.5
    ew, ez = 3.2, 0.15
    k.plinth_ring(b, x0, x1, yf, yb, 0.0, ph, gaps={"front": [(-ew / 2, ew / 2)]})

    rack_a = ew / 2 + 2.6                         # ski rack centre (1.6 m wide)
    note_a = ew / 2 + 0.9                         # noticeboard centre (1.0 m wide)
    bins_a = x0 + 0.8
    bike0, bike1 = max(x0 + 1.9, -(ew / 2 + 0.7) - 5.0), -(ew / 2 + 0.7)
    xs = spread(x0, x1, 1.9, 0.9)
    side_y = spread(yf, yb, 1.9, 1.0)
    count = 0
    balconies = []
    for i in range(n):
        z0, z1 = i * LEVEL_H, (i + 1) * LEVEL_H
        sill = z0 + 1.15
        # balconies on the upper front floors (not over the canopy), each with a door in place of its first window
        bays = [j for j in range(0, len(xs) - 1, 3 if size == "Small" else 4)
                if i > 0 and not (i == 1 and xs[j] - 0.75 < ew / 2 + 1.0 and xs[j + 1] + 0.75 > -ew / 2 - 1.0)]
        doors = {xs[j] for j in bays}
        balconies += [(xs[j] - 0.75, xs[j + 1] + 0.75, z0) for j in bays]
        wins = [("front", yf, x) for x in xs if x not in doors and
                not (i == 0 and (abs(x) < ew / 2 + 0.6 or note_a - 0.6 < x < rack_a + 0.9 or x < bike1 + 0.5))]
        wins += [("back", yb, x) for x in xs]
        wins += [(s, p, y) for s, p in (("left", x0), ("right", x1)) for y in side_y]
        ops = {}
        for side, pos, a in wins:
            ops.setdefault(side, []).append((a, 0.9, sill, sill + 1.0))
        for a in doors:
            ops.setdefault("front", []).append((a, 0.9, z0 + 0.15, z0 + 2.25))
        if i == 0:
            ops.setdefault("front", []).append((0.0, ew, ez, ez + 2.45))
        zw0 = ph if i == 0 else z0
        k.storey(b, x0, x1, yf, yb, zw0, z1, ops, k.PLASTER)
        k.band(b, x0, x1, yf, yb, z1 - 0.12, h=0.12, tag=k.STEEL)    # steel joint bands between the floors
        for side, pos, a in wins:
            lk.small_window(b, side, pos, a, sill)
            count += 1
        for a in doors:
            lk.balcony_door(b, "front", yf, a, z0 + 0.15)
        if i > 0:   # painted panels on the piers between the front windows, two colours (flat, LOD0 and LOD1)
            for j, (xa, xb) in enumerate(zip(xs, xs[1:])):
                m = (xa + xb) / 2
                tag = lk.PANEL if j % 2 == 0 else ("sand", "plaster")
                dk._poly(b.bm, [k.P("front", yf, m - 0.4, z0 + 0.25, 0.015), k.P("front", yf, m + 0.4, z0 + 0.25, 0.015),
                                k.P("front", yf, m + 0.4, z1 - 0.3, 0.015), k.P("front", yf, m - 0.4, z1 - 0.3, 0.015)],
                         tag, dk.OUT["front"])
    lk.corner_boards(b, x0, x1, yf, yb, ph, eave)
    feat["small windows 0.9x1.0"] = count
    for a0, a1, z in balconies:
        lk.metal_balcony(b, "front", yf, a0, a1, z, depth=0.9)
    feat["metal balconies"] = len(balconies)

    # the wide double entrance: two glazed leaves, a step, an orange canopy on two posts, lanterns either side
    for a in (-ew / 4, ew / 4):
        dk.door(b.bm, "front", yf, a, ez, w=ew / 2, h=2.45, lod=lod)
    dk.wbox(b.bm, "front", yf, -ew / 2 - 0.2, ew / 2 + 0.2, 0.0, ez, 0.0, 0.5, k.DECK, c=0.01, lod=lod,
            over={"+z": k.DECK_TOP})
    cd = FRONT_IN["Hostel"] - 0.25
    dk.wbox(b.bm, "front", yf, -ew / 2 - 0.8, ew / 2 + 0.8, 2.85, 3.05, 0.0, cd, ("lift-orange", "plain"), c=0.012,
            lod=lod, over={"+z": k.SLATE_TOP})
    for a in (-ew / 2 - 0.6, ew / 2 + 0.6):
        p = k.P("front", yf, a, 0.0, cd - 0.15)
        dk.gbox(b.bm, (p.x - 0.06, p.y - 0.06, 0.0), (p.x + 0.06, p.y + 0.06, 2.85), k.STEEL, step=None)
    b.roll(k.P("front", yf, -ew / 2 - 0.7, 3.05, cd / 2), k.P("front", yf, ew / 2 + 0.7, 3.05, cd / 2), cd - 0.1, 0.18)
    for a in (-ew / 2 - 0.3, ew / 2 + 0.3):
        seed = dk.lantern(b.bm, "front", yf, a, z=2.1, lod=lod)
        dk.light_pool(b.bm, k.P("front", yf, a, 0.0, 1.1), k.POOL_R, seed, lod=lod)
    b.gap("front", -ew / 2 - 0.9, ew / 2 + 0.9)
    # the name band over the canopy: navy board with light letters
    dk.wbox(b.bm, "front", yf, -ew / 2 - 0.6, ew / 2 + 0.6, 3.15, 3.6, 0.0, 0.06, ("navy", "plain"), lod=lod)
    if b.detail:
        for j in range(6):
            a = -ew / 2 + 0.1 + j * (ew - 0.2) / 5
            dk.wbox(b.bm, "front", yf, a - 0.16, a + 0.16, 3.25, 3.5, 0.06, 0.08, ("snow", "plain"))
    feat["entrance m"] = ew

    ridge = k.roof(b, 0.0, cy, length, span, eave, along="x", pitch=pitch, over_side=OVER, over_gable=OVER, seed=3)
    for side, pos in (("left", x0), ("right", x1)):
        k.gable(b, side, pos, yf, yb, eave, pitch=pitch, window=None)   # boarded timber gables
    t = math.tan(math.radians(pitch))
    k.chimney(b, length / 4, cy + 1.3, eave - 0.5, ridge - 1.3 * t)

    lk.noticeboard(b, "front", yf, note_a, z=0.95, w=1.0, h=0.8)
    prop(b, "ski_rack", "front", yf, rack_a, d=0.1, seed=3)
    lk.bike_rack(b, bike0, bike1, yf - 0.6)
    prop(b, "wheelie_bins", "front", yf, bins_a, d=0.1, count=2)
    b.gap("front", bike0 - 0.6, rack_a + 1.0)
    b.gap("front", bins_a - 0.8, bins_a + 0.8)
    banks = k.snow(b, footprint=(x0, x1, yf, yb))
    return b, banks, feat, dict(eave=eave, n=n)


MAKERS = {"Chalet": chalet, "Guesthouse": guesthouse, "Hostel": hostel}


# --- build -----------------------------------------------------------------------------------------------------

TURN = Matrix.Rotation(math.pi, 3, "Z")


def _turn(bm):
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=TURN)
    for f in bm.faces:
        f.normal_update()


def collection(name=COLLECTION):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)   # a clean view layer for the AO bake


GRID_X = {"Small": -26.0, "Medium": 0.0, "Large": 30.0}
GRID_Y = {"Chalet": 0.0, "Guesthouse": 34.0, "Hostel": 68.0}
STATS = {}


def measure(b, W, D, eave):
    """LOD0 checks on the building frame: every non-pool face below the eave zone inside the footprint (walls, props,
    trim), night parts and the props with their distance to the walls."""
    nk, ns = dk.night_layers(b.bm)
    low = []
    windows, lights, pools = set(), set(), set()
    for f in b.bm.faces:
        kind = f[nk]
        if kind == mb.NIGHT_POOL:
            pools.add(round(f[ns], 5))
            continue
        if kind == mb.NIGHT_WINDOW:
            windows.add(round(f[ns], 5))
        elif kind == mb.NIGHT_ENTRANCE:
            lights.add(round(f[ns], 5))
        tag = dk.get_tag(b.bm, f)
        if tag and tag[1] in mb.SNOW_KINDS:
            continue
        low += [v.co.copy() for v in f.verts if v.co.z < eave - 1.2]
    lo = [min(p[i] for p in low) for i in range(2)]
    hi = [max(p[i] for p in low) for i in range(2)]
    fits = lo[0] >= -W / 2 - 1e-3 and hi[0] <= W / 2 + 1e-3 and lo[1] >= -D / 2 - 1e-3 and hi[1] <= D / 2 + 1e-3
    return dict(fits=fits, low=(lo, hi), windows=len(windows), lights=len(lights), pools=len(pools),
                pools_lit=len(pools & lights), props=list(getattr(b, "props", [])))


def build_design(kind, size, col, bake=True):
    name = name_of(kind, size)
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    W, D, n = TABLE[(kind, size)]
    for lod in (0, 1):
        b, banks, feat, info = MAKERS[kind](size, lod)
        if lod == 0:
            STATS[name] = dict(feat=feat, info=info, m=measure(b, W, D, info["eave"]), untagged=len(dk.untagged_faces(b.bm)))
        _turn(b.bm)
        body = dk.to_object(b.bm, f"{name}_LOD{lod}", root, col)
        rep = mb.finish(body)
        if rep["untagged"] or rep["unknown"]:
            print(f"[lodging] {body.name}: {rep['untagged']} untagged, {rep['unknown']} unknown faces")
        cap = mb.split_snow(body)
        roof_first(body)
        if bake:
            mb.bake_ao(body, cap)
        for side, bm in banks.items():
            _turn(bm)
            mb.finish(dk.to_object(bm, BANK.format(name, side.capitalize()), root, col))
    root.location = (GRID_X[size], GRID_Y[kind], 0.0)
    return root


def roof_first(obj):
    """Moves the MogulDetailRoof slot to index 0, so LOD0 and LOD1 share the roof slot the game swaps."""
    mesh = obj.data
    names = [m.name if m else "" for m in mesh.materials]
    if mb.DETAIL_ROOF_MATERIAL not in names or names.index(mb.DETAIL_ROOF_MATERIAL) == 0:
        return
    i = names.index(mb.DETAIL_ROOF_MATERIAL)
    order = [i] + [j for j in range(len(names)) if j != i]
    remap = {old: new for new, old in enumerate(order)}
    mats = [mesh.materials[j] for j in order]
    indices = [remap[p.material_index] for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, idx in zip(mesh.polygons, indices):
        p.material_index = idx


def designs(only=None):
    for kind in TYPES:
        for size in SIZES:
            if only is None or f"{kind}_{size}" in only:
                yield kind, size


def build_all(only=None, bake=True):
    col = collection()
    for kind, size in designs(only):
        build_design(kind, size, col, bake)
    show(0, heavy=False)


def show(lod=0, heavy=False, only=None):
    for o in collection().objects:
        if o.type == "MESH":
            root = o.parent.name if o.parent else ""
            visible = (mb.lod_of(o.name) == lod and (heavy or "_SnowCap_" not in o.name)
                       and (only is None or root in only))
            o.hide_set(not visible)
            o.hide_render = not visible


def _world_verts(obj, keep=None):
    me = obj.data
    return [me.vertices[i].co for p in me.polygons if keep is None or keep(p) for i in p.vertices]


def report(only=None):
    """Per design: walls and props inside the footprint, roof reach past the footprint with the Heavy cap, level
    heights, triangles per LOD against the budget, materials, night parts, props and their distance to the walls."""
    lines, ok = [], True
    for kind, size in designs(only):
        name = name_of(kind, size)
        W, D, n = TABLE[(kind, size)]
        w = walls_of(kind, size)
        st = STATS[name]
        objs = {o.name: o for o in bpy.data.objects[name].children if o.type == "MESH"}
        t0 = sum(mb.triangles(o) for nm, o in objs.items() if mb.lod_of(nm) == 0)
        t1 = sum(mb.triangles(o) for nm, o in objs.items() if mb.lod_of(nm) == 1)
        cap0 = sum(mb.triangles(o) for nm, o in objs.items() if mb.lod_of(nm) == 0 and "_SnowCap_" in nm)
        budget = mb.lod_budget(element_of(size), 0)
        body0, cap = objs[f"{name}_LOD0"], objs[f"{name}_SnowCap_LOD0"]
        roof_idx = [i for i, m in enumerate(body0.data.materials) if m and m.name == mb.DETAIL_ROOF_MATERIAL]
        pts = _world_verts(body0, lambda p: p.material_index in roof_idx and p.normal.z > 0.3 and p.area > 2.0)
        pts += _world_verts(cap)
        bare = _world_verts(body0, lambda p: p.material_index in roof_idx and p.normal.z > 0.3 and p.area > 2.0)
        reach = max(max(abs(v.x) for v in pts) - W / 2, max(abs(v.y) for v in pts) - D / 2)
        over = max(max(abs(v.x) for v in bare) - W / 2, max(abs(v.y) for v in bare) - D / 2)
        mats = sorted({m.name for o in objs.values() for m in o.data.materials if m})
        mats_ok = all(m.startswith("MogulDetail") for m in mats)
        m = st["m"]
        level_h = st["info"]["eave"] / n
        props = m["props"]
        dists = []
        for pname, x, y in props:
            dx = max(w["x0"] - x, 0.0, x - w["x1"])
            dy = max(w["yf"] - y, 0.0, y - w["yb"])
            dists.append((pname, math.hypot(dx, dy), abs(x) <= W / 2 and abs(y) <= D / 2))
        props_ok = len({p for p, _, _ in dists}) >= 3 and all(d <= 1.5 and inside for _, d, inside in dists)
        night_ok = m["lights"] >= 1 and m["pools"] >= 1 and m["pools_lit"] == m["pools"] and m["windows"] > 0
        fails = []
        if not m["fits"]:
            fails.append(f"outside footprint {m['low']}")
        if reach > 1.2 + 1e-3:
            fails.append("roof reach")
        if not 2.8 - 1e-3 <= level_h <= 3.2 + 1e-3:
            fails.append("level height")
        if t0 > budget:
            fails.append("LOD0 over budget")
        if t1 > LOD1_SHARE * budget:
            fails.append("LOD1 over 30 %")
        if not mats_ok:
            fails.append("materials")
        if not props_ok:
            fails.append("props")
        if not night_ok:
            fails.append("night parts")
        if st["untagged"]:
            fails.append(f"{st['untagged']} untagged")
        ok &= not fails
        feat = ", ".join(f"{a} {b}" for a, b in st["feat"].items())
        ptxt = ", ".join(f"{p} {d:.2f} m" for p, d, _ in dists)
        lines.append(
            f"{name:26s} {design_id(kind, size):18s} footprint {W:.0f}x{D:.0f}  walls {w['x1'] - w['x0']:.1f}x"
            f"{w['yb'] - w['yf']:.1f} (front wall {w['yf'] + D / 2:.1f} m back) {'fit' if m['fits'] else 'OUTSIDE'}"
            f"  roof past footprint {over:.2f} m, incl. Heavy cap {reach:.2f} m  levels {n} x {level_h:.2f} m"
            f"  pitch {PITCH[kind]:.0f} deg  tris LOD0 {t0} (snow {cap0}) / {budget}  LOD1 {t1} / "
            f"{int(LOD1_SHARE * budget)} ({t1 / t0:.0%} of LOD0)  materials {'+'.join(mats)}"
            f"  night: windows {m['windows']}, entrance lights {m['lights']}, pools {m['pools']}"
            f"  props: {ptxt}  [{feat}]  {'ok' if not fails else 'FAIL: ' + '; '.join(fails)}")
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


def export_all(only=None):
    """FBX per design (root at the origin; the meshes are already in the exported frame)."""
    import build_apartments as ba
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, size in designs(only):
        root = bpy.data.objects[name_of(kind, size)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        meshes = [c for c in root.children if c.type == "MESH"]
        saved_slots = [ba.merge_detail_slots(m) for m in meshes]
        try:
            paths.append(mb.export_fbx(root.name, SUBFOLDER, night_lean=mb.NIGHT_LEAN[LEAN[kind]]))
        finally:
            for m, s in zip(meshes, saved_slots):
                ba.restore_slots(m, s)
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


def place(layout):
    """Moves roots: {name: (x, y)}; unnamed roots go back to the grid. Roots are turned back (front to -Y)."""
    for kind, size in designs():
        name = name_of(kind, size)
        o = bpy.data.objects.get(name)
        if o is None:
            continue
        x, y = layout.get(name, (GRID_X[size], GRID_Y[kind]))
        o.location = (x, y, 0.0)
        o.rotation_euler = (0.0, 0.0, math.pi)


def row(names, gap=8.0):
    widths = [TABLE[tuple(n.split("_")[1:])][0] for n in names]
    total = sum(widths) + gap * (len(widths) - 1)
    xs, x = [], -total / 2
    for wd in widths:
        xs.append(x + wd / 2)
        x += wd + gap
    return xs


def game_camera(path, c, distance=150.0, resolution=(1920, 1080), crop=(0.3, 0.7, 0.4, 0.62)):
    """Default game camera: pitch 42 degrees, vertical FOV 60 degrees, looking along +Y at the fronts; plus the
    true-pixel crop of the middle."""
    import apartment_kit as ak
    pitch = math.radians(42)
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ReviewCamera")
    lens = 18 / math.tan(math.radians(30))
    eye = (c[0], c[1] - distance * math.cos(pitch), c[2] + distance * math.sin(pitch))
    cam = bpy.data.objects.get("ReviewCamera")
    cam.data.sensor_fit, cam.data.sensor_height = "VERTICAL", 36.0
    out = [ak.render_review(path, eye, c, lens=lens, resolution=resolution)]
    x0, x1, y0, y1 = crop
    scene.render.use_border, scene.render.use_crop_to_border = True, True
    scene.render.border_min_x, scene.render.border_max_x = x0, x1
    scene.render.border_min_y, scene.render.border_max_y = y0, y1
    out.append(ak.render_review(path.replace(".png", "_crop.png"), eye, c, lens=lens, resolution=resolution))
    scene.render.use_border = scene.render.use_crop_to_border = False
    cam.data.sensor_fit = "AUTO"
    return out


def render_close(only=None, heavy_back=True):
    """Close renders of each design (front-left, bare Moderate look and Heavy; back Heavy) into review/."""
    import apartment_kit as ak
    out_dir = os.path.join(HERE, "review")
    os.makedirs(out_dir, exist_ok=True)
    ak.review_stage(size=300.0)
    bpy.context.scene.eevee.taa_render_samples = 16
    out = []
    for kind, size in designs(only):
        name = name_of(kind, size)
        W, D, n = TABLE[(kind, size)]
        place({name: (0.0, 0.0)})
        for nm in NAMES:
            if nm != name and nm in bpy.data.objects:
                bpy.data.objects[nm].location = (500.0, 500.0, 0.0)
        r = max(W, D) * 1.25 + 4
        for heavy in (False, True):
            ak.set_roof_look(True)
            show(0, heavy=heavy, only=[name])
            tag = "heavy" if heavy else "bare"
            out.append(ak.render_review(os.path.join(out_dir, f"{kind}_{size}_{tag}.png"), (-0.55 * r, -r, 0.55 * r),
                                        (0.0, 0.0, n * 1.6), lens=35, resolution=(1200, 800)))
            if heavy and heavy_back:
                out.append(ak.render_review(os.path.join(out_dir, f"{kind}_{size}_heavy_back.png"),
                                            (0.6 * r, r, 0.5 * r), (0.0, 0.0, n * 1.6), lens=35, resolution=(1200, 800)))
        if size == "Medium" or kind == "Chalet":
            show(0, heavy=False, only=[name])
            out.append(ak.render_review(os.path.join(out_dir, f"{kind}_{size}_entrance.png"), (-2.5, -D / 2 - 7.0, 2.6),
                                        (0.0, -D / 2 + 1.5, 1.6), lens=35, resolution=(1200, 800)))
    ak.roof_material()
    place({})
    show(0)
    return out


def render_game(path_dir=None):
    """The three Medium designs side by side from the default game camera at 40, 150 and 350 m (Moderate look)."""
    import apartment_kit as ak
    path_dir = path_dir or os.path.join(HERE, "review")
    os.makedirs(path_dir, exist_ok=True)
    ak.review_stage(size=800.0)
    ak.set_roof_look(True)
    mids = [name_of(t, "Medium") for t in TYPES]
    place({nm: (500.0, 500.0) for nm in NAMES})
    place({**{nm: (500.0, 500.0) for nm in NAMES}, **dict(zip(mids, [(x, 0.0) for x in row(mids)]))})
    show(0, heavy=False, only=mids)
    out = []
    for dist in (40.0, 150.0, 350.0):
        out += game_camera(os.path.join(path_dir, f"side_by_side_game_camera_{int(dist)}m.png"), (0.0, 0.0, 3.0), dist)
    ak.roof_material()
    place({})
    show(0)
    return out


def review_set(only=None):
    """The §8.10 review set per Medium design via review_kit (into review/<name>/, not committed)."""
    import review_kit as rk
    out = {}
    for kind, size in designs(only):
        if size != "Medium":
            continue
        name = name_of(kind, size)
        root = bpy.data.objects[name]
        saved = root.location.copy(), root.rotation_euler.copy()
        root.location, root.rotation_euler = (0.0, 0.0, 0.0), (0.0, 0.0, math.pi)
        bpy.context.view_layer.update()
        try:
            out[name] = rk.review(root, element_of(size), area=os.path.join("buildings", "lodging"), model=name)
        finally:
            root.location, root.rotation_euler = saved
            bpy.context.view_layer.update()
    return out


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = set(args[args.index("--only") + 1].split(",")) if "--only" in args else None
    renders = set(args[args.index("--render") + 1].split(",")) if "--render" in args else set()
    reset_scene()
    build_all(only, bake="--no-bake" not in args)
    rep = report(only)
    if only is None:
        with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
            f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-export" not in args:
        print("EXPORTS", export_all(only))
    if "--no-save" not in args and only is None:
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
        print("SAVED", BLEND)
    if "review" in renders:
        print("REVIEW", review_set(only))
    if "close" in renders:
        print("RENDERS", render_close(only))
    if "game" in renders:
        print("RENDERS", render_game())


if __name__ == "__main__":
    main()
