"""The 8 apartment designs at the look-and-feel detail level (game-art-detail-apartments; look-and-feel §7.3, §8.6),
assembled from the shared building parts (art/blender/buildings/building_parts.py) on the detail kit.

    blender --background --factory-startup --python art/blender/buildings/apartments/build_apartments.py -- [--review] [--export] [--only Medium_Regular]

Each design is an empty "Apartment_{Size}_{Variant}" with these children:
    Apartment_{Size}_{Variant}_LOD0 / _LOD1                body (MogulDetail_<kind> + MogulDetailRoof, slot 0)
    Apartment_{Size}_{Variant}_SnowCap_LOD0 / _LOD1        Heavy snow: roof cap, rolls, icicles (LOD0)
    Apartment_{Size}_{Variant}_SnowCap_Bank{Side}_LOD0     Heavy snow bank along one wall side (Front, Back, Left,
                                                           Right), hidden in the game where the floor stands on poles
The impostor (12-triangle box card) is baked in Unity from the prefab.

Pipeline per design and LOD (look-and-feel §8.1): build the tagged bmesh (building_parts / detail_kit), turn it 180 deg
about Z so the front faces Blender +Y (Unity +Z), mb.finish, roof material to slot 0, mb.split_snow, mb.bake_ao; the
banks are finished without a bake (snow on snow stays white). Reviews turn the root back (object rotation only) so
the review cameras see the front; the export runs with the root unturned.

How the designs differ from outside:
- Small: 1 level, gable to the front, one door, balcony with a door on the front gable.
- Medium: 1 level, longer, covered veranda along the front.
- Double: 2 levels, two front doors either side of a stone pilaster, balconies with doors on level 2.
- Large: 3 levels, cross gable over the entrance, balconies on levels 2 and 3.
- Luxurious: the same living body on a 3 m cut-stone garage level (1 door Small/Medium, 2 Double/Large); the entrance
  moves to an exterior side stair (both sides on the Double); larger glazing without shutters, carved railings,
  extra lanterns and a name board.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.dirname(os.path.dirname(HERE))
for path in (BLENDER, os.path.dirname(HERE), HERE):
    if path not in sys.path:
        sys.path.insert(0, path)

import building_parts as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

SIZES = {  # width X, depth Y, living levels
    "Small": (9.0, 8.0, 1),
    "Medium": (12.0, 9.0, 1),
    "Double": (12.0, 9.0, 2),
    "Large": (15.0, 11.0, 3),
}
VARIANTS = ("Regular", "Luxurious")
# LOD0 budget including snow and props (look-and-feel §5); LOD1 within 30 %
BUDGET = {"Small": 10000, "Medium": 12000, "Double": 16000, "Large": 22000}
LOD1_SHARE = 0.3
COLLECTION = "Apartments"
SPACING_X = 34.0
SPACING_Y = 36.0
BANK = "{}_SnowCap_Bank{}_LOD0"


def name_of(size, variant):
    return f"Apartment_{size}_{variant}"


def element_of(size):
    return f"apartment-{size.lower()}"


class Win:
    """A window in a storey wall: side, centre along the wall, size, sill above the storey floor."""

    def __init__(self, side, a, w, h, sill, shutters, flower=False):
        self.side, self.a, self.w, self.h, self.sill, self.shutters, self.flower = side, a, w, h, sill, shutters, flower


def assemble(size, variant, lod):
    """Returns the Build (body bmesh and snow lines) and the bank bmeshes {side: bmesh} of one design and LOD."""
    W, D, n = SIZES[size]
    lux = variant == "Luxurious"
    b = k.Build(lod)
    if size == "Large":
        # budget trims (design 7, §8.9): wider railing boards and icicles on half the eave length
        b.board_spacing, b.icicle_share, b.carved_spacing, b.grid_step = 0.2, 0.5, 0.25, 1.5
    zb = k.LEVEL_H if lux else 0.0              # bottom of the first living level
    eave = zb + n * k.LEVEL_H
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    inset = 1.5 if size == "Medium" else 0.0
    yf = y0 + inset                               # front wall of the living levels
    t = math.tan(math.radians(k.PITCH))
    carved = lux
    shut = not lux
    seed = [0]

    def win(side, a, level, w=None, h=None, sill=1.1, flower=None, shutters=None):
        if w is None:
            w = (1.4 if side in ("front", "back") else 1.3) if lux else (1.1 if side in ("front", "back") else 1.0)
        if h is None:
            h = 1.5 if lux else (1.3 if side in ("front", "back") else 1.2)
        if lux:
            sill = 0.9
        if flower is None:
            flower = side == "front" and level == 0 and not lux
        if shutters is None:
            shutters = shut and side != "back"     # shutters beside the front and side windows
        return Win(side, a, w, h, sill, shutters, flower)

    windows = {i: [] for i in range(n)}          # per living level
    doors = {i: [] for i in range(n)}            # (side, a, w, h, z_rel, entrance)
    balconies = []                               # (side, pos, a0, a1, level)
    props = []                                   # (kind, side, a, kwargs)

    # ---- per-design layout (front at -Y) --------------------------------------------------------------------------
    if size == "Small":
        if lux:
            windows[0] += [win("front", a, 0) for a in (-2.8, 0.0, 2.8)]
            windows[0] += [win("right", -2.0, 0)]
        else:
            doors[0].append(("front", 0.0, 1.0, 2.1, k.FLOOR_Z, True))
            windows[0] += [win("front", a, 0) for a in (-2.6, 2.6)]
            windows[0] += [win("right", a, 0) for a in (-1.6, 1.6)]
        windows[0] += [win("back", a, 0) for a in (-2.3, 2.3)]
        windows[0] += [win("left", a, 0) for a in (-1.6, 1.6)]
        props += [("ski_rack", "left", -2.9 if not lux else -2.6, {"seed": 1}), ("wheelie_bins", "back", 0.0, {}),
                  ("firewood", "right" if not lux else "left", 2.9 if not lux else 2.9, {"length": 1.2}),
                  ]
    elif size == "Medium":
        if lux:
            windows[0] += [win("front", a, 0) for a in (-3.5, -0.8, 2.2, 4.8)]
            windows[0] += [win("right", 3.2, 0)]
        else:
            doors[0].append(("front", -3.5, 1.0, 2.1, k.FLOOR_Z, True))
            windows[0] += [win("front", a, 0) for a in (-0.4, 3.2)]
            windows[0] += [win("right", a, 0) for a in (0.2, 2.8)]
        windows[0] += [win("back", a, 0) for a in (-4.0, -1.3, 1.3, 4.0)]
        windows[0] += [win("left", a, 0) for a in (0.2, 2.8)]
        props += [("wheelie_bins", "left", 3.6, {}), ("firewood", "right" if not lux else "back", -1.7 if not lux else -2.65,
                                                       {"length": 1.2})]
        if lux:
            props += [("ski_rack", "left", -2.8, {"seed": 2})]
    elif size == "Double":
        if lux:
            windows[0] += [win("front", a, 0) for a in (-4.6, -2.3, 2.3, 4.6)]
            for side in ("left", "right"):
                windows[0].append(win(side, 2.4, 0))
        else:
            for a in (-2.5, 2.5):
                doors[0].append(("front", a, 1.0, 2.1, k.FLOOR_Z, True))
            windows[0] += [win("front", a, 0) for a in (-4.7, 4.7)]
            for side in ("left", "right"):
                windows[0] += [win(side, a, 0) for a in (-2.0, 2.0)]
        for a in (-1.6, 1.6):
            doors[1].append(("front", a, 0.9, 2.1, 0.0, False))
        windows[1] += [win("front", a, 1) for a in (-4.4, 4.4)]
        for level in (0, 1):
            windows[level] += [win("back", a, level) for a in (-4.5, -1.6, 1.6, 4.5)]
        for side in ("left", "right"):
            windows[1] += [win(side, a, 1) for a in (-2.0, 2.0)]
        balconies += [("front", -5.75, -0.35, 1), ("front", 0.35, 5.75, 1)]
        props += [("wheelie_bins", "back", 3.05, {"count": 3}), ("firewood", "back", -3.05, {"length": 1.6})]
        props += [("ski_rack", "left" if not lux else "back", -3.3 if not lux else 0.0, {"seed": 3})]
    else:  # Large
        if lux:
            windows[0] += [win("front", a, 0) for a in (-5.5, -2.6, 0.0, 2.6, 5.5)]
            windows[0].append(win("right", 3.0, 0))
        else:
            doors[0].append(("front", 0.0, 1.0, 2.1, k.FLOOR_Z, True))
            windows[0] += [win("front", a, 0) for a in (-5.5, -2.6, 2.6, 5.5)]
            windows[0] += [win("right", a, 0) for a in (-3.0, 0.0, 3.0)]
        for level in (1, 2):
            doors[level].append(("front", 0.0, 0.9, 2.1, 0.0, False))
            windows[level] += [win("front", a, level) for a in (-5.5, -2.8, 2.8, 5.5)]
            windows[level] += [win("right", a, level) for a in (-3.0, 0.0, 3.0)]
            balconies.append(("front", -7.1, 7.1, level))
        for level in range(3):
            windows[level] += [win("back", a, level) for a in (-5.5, -2.8, 0.0, 2.8, 5.5)]
            windows[level] += [win("left", a, level) for a in (-3.0, 0.0, 3.0)]
        props += [("wheelie_bins", "back", -4.15, {"count": 3}), ("firewood", "back", 4.15, {"length": 1.6}),
                  ("ski_rack", "left", -4.6 if not lux else 4.4, {"seed": 4})]   # the minimum three (design 7)

    # ---- garage level and plinth ------------------------------------------------------------------------------------
    k.floor(b, x0, x1, y0, y1, 0.0)
    stair_sides = (["left", "right"] if size == "Double" else ["right"]) if lux else []
    stair_y = {}
    if lux:
        xs = k.garage_level(b, W, D, doors=1 if size in ("Small", "Medium") else 2,
                            window_sides=[s for s in ("left", "right") if s not in stair_sides])
        for x in xs:
            lamp_seed = dk.lantern(b.bm, "front", y0, x + 1.85, z=2.3, lod=lod)
            dk.light_pool(b.bm, k.P("front", y0, x + 1.85, 0.0, 1.1), k.POOL_R, lamp_seed, lod=lod)
        board_x = (xs[0] + 1.5 + 1.4) if len(xs) == 1 else 0.0
        if len(xs) == 1 and board_x + 0.8 > W / 2 - 0.5:
            board_x = xs[0] - 2.7
        k.name_board(b, "front", y0, board_x, 1.8)
        for side in stair_sides:
            pos = x0 if side == "left" else x1
            stair_y[side] = k.side_stair(b, side, pos, D, zb, carved=carved)
    else:
        gaps = {}
        for side, a, w, h, z, entrance in doors[0]:
            gaps.setdefault(side, []).append((a - w / 2, a + w / 2))
        plinth_sides = [s for s in k.SIDES if not (size == "Medium" and s == "front")]
        # the plinth band of the first level; on multi-level Regulars the ground floor is plastered above it
        ph = k.PLINTH_H if n == 1 else 0.6
        k.plinth_ring(b, x0, x1, yf, y1, 0.0, ph, gaps=gaps, sides=plinth_sides)

    # ---- storeys ----------------------------------------------------------------------------------------------------
    for i in range(n):
        z0 = zb + i * k.LEVEL_H
        z1 = z0 + k.LEVEL_H
        ops = {}
        for wnd in windows[i]:
            ops.setdefault(wnd.side, []).append((wnd.a, wnd.w, z0 + wnd.sill, z0 + wnd.sill + wnd.h))
        for side, a, w, h, zr, entrance in doors[i]:
            ops.setdefault(side, []).append((a, w, z0 + zr, z0 + zr + h))
        if i == 0 and lux:
            for side in stair_sides:
                ops.setdefault(side, []).append((stair_y[side], 1.0, z0 + 0.05, z0 + 0.05 + 2.1))
        if lux:
            zw0 = z0
        elif i == 0:
            zw0 = k.PLINTH_H if n == 1 else 0.6
        else:
            zw0 = z0
        tag = k.PLASTER if (n > 1 and i == 0 and not lux) else k.PLANKS
        tops = {}
        if inset and i == n - 1:
            tops["front"] = eave + inset * t
        if size == "Medium":
            # the veranda: the set-back front wall runs from the deck up under the roof
            k.storey(b, x0, x1, yf, y1, zw0, z1, {s: o for s, o in ops.items() if s != "front"}, tag,
                     sides=("back", "left", "right"))
            k.storey(b, x0, x1, yf, y1, z0 + 0.3 if lux else 0.3, z1, {"front": ops.get("front", [])}, tag, tops,
                     sides=("front",))
        else:
            k.storey(b, x0, x1, yf, y1, zw0, z1, ops, tag, tops)
        k.corners(b, x0, x1, yf, y1, zw0, z1)
        k.band(b, x0, x1, yf, y1, z1 - 0.16)
        for wnd in windows[i]:
            pos = {"front": yf, "back": y1, "left": x0, "right": x1}[wnd.side]
            seed[0] += 1
            k.window(b, wnd.side, pos, wnd.a, z0 + wnd.sill, wnd.w, wnd.h, wnd.shutters, wnd.flower, seed=seed[0],
                     roll_profile=1 if z0 >= k.LEVEL_H else None)
        for side, a, w, h, zr, entrance in doors[i]:
            pos = {"front": yf, "back": y1, "left": x0, "right": x1}[side]
            if entrance:
                under_roof = size == "Medium"
                # no canopy under a balcony: the balcony already shelters the door
                covered = any(bs == side and ba0 <= a <= ba1 and bl == i + 1 for bs, ba0, ba1, bl in balconies)
                k.door(b, side, pos, a, z0 + zr, w, h, ground=0.3 if under_roof else 0.0,
                       canopy=not (under_roof or covered),
                       lamp=1, step=not under_roof, gap=not under_roof)
            else:
                k.door(b, side, pos, a, z0 + zr, w, h, canopy=False, lamp=0, number=False, mat=False, step=False,
                       gap=False)
        if i == 0 and lux:
            for side in stair_sides:
                pos = x0 if side == "left" else x1
                k.door(b, side, pos, stair_y[side], z0 + 0.05, 1.0, 2.1, canopy=True, lamp=1 if side == "right" else -1,
                       step=False, gap=False, pool=False)
    for side, a0, a1, level in balconies:
        clear = [(a - w / 2 - 0.3, a + w / 2 + 0.3) for s_, a, w, h, zr, e in doors[level - 1] if s_ == side]
        clear += [(wn.a - wn.w / 2 - 0.1, wn.a + wn.w / 2 + 0.1) for wn in windows[level - 1] if wn.side == side]
        k.balcony(b, side, yf, a0, a1, zb + level * k.LEVEL_H, carved=carved, clear=clear)
    if size == "Double":
        # the stone pilaster between the two homes
        dk.cbox(b.bm, (-0.3, y0 - 0.15, zb), (0.3, y0, eave), k.CUT_STONE, c=0.015, lod=lod)

    # ---- veranda (Medium) -------------------------------------------------------------------------------------------
    if size == "Medium":
        door_a = -3.5
        k.veranda(b, x0, x1, y0, yf, zb, eave, carved=carved, posts=(x0 + 0.15, -2.0, 2.0, x1 - 0.15),
                  opening=None if lux else (door_a - 0.7, door_a + 0.7))
        if not lux:
            props += [("ski_rack", "front", -5.0, {"seed": 2, "_z": 0.0, "_d": 1.5 + 0.55})]

    # ---- roof, gables, chimney -------------------------------------------------------------------------------------
    if size == "Small":
        ridge = k.roof(b, 0.0, 0.0, D, W, eave, along="y", seed=1, metal=k.COPPER if lux else None)
        k.gable(b, "front", y0, x0, x1, eave, window=None, extra=[(0.0, 0.8, eave, eave + 1.85)])
        k.door(b, "front", y0, 0.0, eave, 0.8, 1.85, canopy=False, lamp=0, number=False, mat=False, step=False, gap=False)
        k.gable(b, "back", y1, x0, x1, eave, window=(0.8, 0.8))
        k.balcony(b, "front", y0, -2.4, 2.4, eave, carved=carved)
        k.chimney(b, 1.2, 2.2, eave - 0.5, ridge)
    else:
        ridge = k.roof(b, 0.0, 0.0, W, D, eave, along="x", seed=2, metal=k.COPPER if lux else None)
        for side, pos in (("left", x0), ("right", x1)):
            k.gable(b, side, pos, y0, y1, eave, window=(0.9, 0.9))
        if size == "Large":
            cy = y0 + 2.5
            cross = k.roof(b, 0.0, cy, 5.0, 5.0, eave, along="y", pitch=40.0, over_side=0.6, over_gable=0.6,
                           rafters=False, gutters=False, banks=False, icicles=False, seed=3, gable_ends=(True, False))
            k.gable(b, "front", y0, -2.5, 2.5, eave, pitch=40.0, window=(1.2, 1.1), sill=0.5)
            _ = cross
        k.chimney(b, W / 2 - 3.0, 1.6, eave - 0.5, ridge)

    # ---- props (LOD0) ----------------------------------------------------------------------------------------------
    walls = {"front": yf, "back": y1, "left": x0, "right": x1}
    for kind, side, a, kw in props:
        kw = dict(kw)
        z = kw.pop("_z", 0.0)
        d = kw.pop("_d", 0.05 if lux else 0.15)
        pos = walls[side]
        if kind == "firewood":
            k.firewood(b, side, pos, a, z=z, d=d, **kw)
        else:
            k.prop(b, kind, side, pos, a, z=z, d=d, **kw)

    # ---- Heavy snow ------------------------------------------------------------------------------------------------
    banks = k.snow(b, footprint=(x0, x1, y0, y1))
    return b, banks


# --- objects ----------------------------------------------------------------------------------------------------------

TURN = Matrix.Rotation(math.pi, 3, "Z")


def _turn(bm):
    import bmesh
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=TURN)
    for f in bm.faces:
        f.normal_update()


def roof_first(obj):
    """Moves the MogulDetailRoof slot to index 0, so LOD0 and LOD1 share the roof slot the game swaps."""
    mesh = obj.data
    names = [m.name if m else "" for m in mesh.materials]
    if mb.DETAIL_ROOF_MATERIAL not in names:
        return
    i = names.index(mb.DETAIL_ROOF_MATERIAL)
    if i == 0:
        return
    order = [i] + [j for j in range(len(names)) if j != i]
    remap = {old: new for new, old in enumerate(order)}
    mats = [mesh.materials[j] for j in order]
    indices = [remap[p.material_index] for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, idx in zip(mesh.polygons, indices):
        p.material_index = idx


def build_design(size, variant, collection, bake=True):
    name = name_of(size, variant)
    root = bpy.data.objects.get(name)
    if root is None:
        root = bpy.data.objects.new(name, None)
        collection.objects.link(root)
    for lod in (0, 1):
        b, banks = assemble(size, variant, lod)
        _turn(b.bm)
        body = dk.to_object(b.bm, f"{name}_LOD{lod}", root, collection)
        report = mb.finish(body)
        if report["untagged"] or report["unknown"]:
            print(f"[apartments] {body.name}: {report['untagged']} untagged, {report['unknown']} unknown faces")
        cap = mb.split_snow(body)
        roof_first(body)
        if bake:
            mb.bake_ao(body, cap)
        for side, bm in banks.items():
            _turn(bm)
            bank = dk.to_object(bm, BANK.format(name, side.capitalize()), root, collection)
            mb.finish(bank)
    return root


def _collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def clear():
    col = bpy.data.collections.get(COLLECTION)
    if col is not None:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def designs(only=None):
    for size in SIZES:
        for variant in VARIANTS:
            if only and f"{size}_{variant}" not in only:
                continue
            yield size, variant


def build_all(only=None, bake=True):
    clear()
    col = _collection()
    for i, size in enumerate(SIZES):
        for j, variant in enumerate(VARIANTS):
            if only and f"{size}_{variant}" not in only:
                continue
            root = build_design(size, variant, col, bake=bake)
            root.location = (i * SPACING_X, j * SPACING_Y, 0.0)
    return report(only)


def report(only=None):
    """Per design: triangles per LOD (Heavy cap, banks and props included) against BUDGET, LOD1 against 30 %."""
    lines, ok = [], True
    for size, variant in designs(only):
        root = bpy.data.objects[name_of(size, variant)]
        totals = {}
        for o in root.children:
            if o.type == "MESH":
                lod = mb.lod_of(o.name)
                totals[lod] = totals.get(lod, 0) + mb.triangles(o)
        t0, t1 = totals.get(0, 0), totals.get(1, 0)
        budget = BUDGET[size]
        good = t0 <= budget and t1 <= LOD1_SHARE * budget
        ok &= good
        lines.append(f"{root.name:28s} tris LOD0 {t0:6d} / {budget}  LOD1 {t1:5d} / {int(LOD1_SHARE * budget)}"
                     f"  {'OK' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    text = "\n".join(lines)
    print(text)
    return text


def review_all(only=None):
    """The §8.10 review set per design into art/blender/buildings/apartments/review/<name>/ (not committed)."""
    import review_kit as rk
    out = {}
    for size, variant in designs(only):
        root = bpy.data.objects[name_of(size, variant)]
        saved = root.location.copy(), root.rotation_euler.copy()
        root.location = (0.0, 0.0, 0.0)
        root.rotation_euler = (0.0, 0.0, math.pi)     # front back to -Y for the review cameras
        bpy.context.view_layer.update()
        try:
            out[root.name] = rk.review(root, element_of(size), area=os.path.join("buildings", "apartments"),
                                       model=root.name)
        finally:
            root.location, root.rotation_euler = saved
            bpy.context.view_layer.update()
    return out


def export_all(only=None):
    """FBX per design into Content/Models/Buildings/Apartments (root at the origin, unturned, while exporting)."""
    paths = []
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        o.hide_set(False)
        o.hide_render = False
    for size, variant in designs(only):
        root = bpy.data.objects[name_of(size, variant)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        root.rotation_euler = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        meshes = [o for o in root.children if o.type == "MESH"]
        saved_slots = [merge_detail_slots(o) for o in meshes]
        try:
            lean = mb.NIGHT_LEAN["warm" if root.name.endswith("Luxurious") else "default"]  # night-look D3
            paths.append(mb.export_fbx(root.name, os.path.join("Buildings", "Apartments"), night_lean=lean))
        finally:
            for o, s in zip(meshes, saved_slots):
                restore_slots(o, s)
            root.location = saved
    return paths


def merge_detail_slots(obj):
    """For the export only: every MogulDetail_<kind> slot becomes one MogulDetail_plain slot (the kind travels in
    the AO colour's G, and Unity maps every kind to the one MogulPaletteDetail material anyway), so each mesh imports
    with one detail submesh plus the roof: two draw calls per body instead of one per kind. The roof stays slot 0.
    Returns what restore_slots needs."""
    mesh = obj.data
    mats = list(mesh.materials)
    indices = [p.material_index for p in mesh.polygons]
    roof = [i for i, m in enumerate(mats) if m is not None and m.name == mb.DETAIL_ROOF_MATERIAL]
    mesh.materials.clear()
    new = []
    if roof:
        new.append(mats[roof[0]])
    if any(i not in roof for i in set(indices)):
        new.append(mb.detail_material("plain"))
    for m in new:
        mesh.materials.append(m)
    detail_slot = 1 if roof else 0
    for p, i in zip(mesh.polygons, indices):
        p.material_index = 0 if i in roof else detail_slot
    return mats, indices


def restore_slots(obj, saved):
    mats, indices = saved
    mesh = obj.data
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, i in zip(mesh.polygons, indices):
        p.material_index = i


def main(argv):
    only = None
    if "--only" in argv:
        only = argv[argv.index("--only") + 1].split(",")
    build_all(only, bake="--no-bake" not in argv)
    if "--review" in argv:
        review_all(only)
    if "--export" in argv:
        export_all(only)
    if "--save" in argv:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "apartments.blend"))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
