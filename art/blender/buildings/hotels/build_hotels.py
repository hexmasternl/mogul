"""The hotel kits (assets-hotel-assets design §3, game-art-detail-hotels), built from hotel_kit, with the report, the
AO bake, review assemblies and renders, and the export.

Headless:
    blender -b --factory-startup --python art/blender/buildings/hotels/build_hotels.py -- [--no-bake] [--export]
        [--review] [--save]
writes report.txt next to this file; --export writes Content/Models/Buildings/Hotels/Hotel_{Variant}_{Module}.fbx.

Each variant x module is an empty "Hotel_{Variant}_{Module}" with the piece children
    Hotel_{Variant}_{Module}_{Ground|Guest|GuestB|GuestC|Roof|SnowCap|SnowBank}_0    (LOD 0)
    Hotel_{Variant}_{Module}_{Ground|Guest|Roof|SnowCap|SnowBank}_1                  (LOD 1; one Guest variant)
named without a _LOD suffix so Unity makes no LODGroup; the HotelAssembler merges them per hotel instead.
Every piece is finished (palette UV, Detail UV, AO colour, detail materials) and baked (look-and-feel §8.4): the
Ground with its SnowBank and the ground plane, the Roof with its SnowCap, each Guest variant on its own.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.dirname(os.path.dirname(HERE))
for path in (BLENDER, os.path.dirname(HERE), HERE):
    if path not in sys.path:
        sys.path.insert(0, path)

import hotel_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402

KIT = "HotelKit"
REVIEW = "HotelReview"
BUDGET = {  # LOD0 triangles per piece (game-art-detail-hotels design D2, tuned by this report); LOD1 within 25 %
    ("Guest", "Section"): 470, ("Guest", "EndCap"): 640, ("Guest", "Entrance"): 820,
    ("Ground", "Section"): 1000, ("Ground", "EndCap"): 1400, ("Ground", "Entrance"): 4000,
    ("Roof", "Section"): 400, ("Roof", "EndCap"): 500, ("Roof", "Entrance"): 450,
    ("SnowCap", None): 260, ("SnowBank", "Section"): 100, ("SnowBank", "EndCap"): 180, ("SnowBank", "Entrance"): 160,
}
HOTEL_BUDGET = 200000   # widest Large hotel at LOD0 with Heavy snow (design D2)
STORIES = {"Small": 4, "Medium": 8, "Large": 20}
WIDEST = {"Small": 2, "Medium": 4, "Large": 8}   # sections per side of the widest hotel (HotelDesign)


def collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def root_name(variant, module):
    return f"Hotel_{variant}_{module}"


def obj(variant, module, piece, lod):
    return bpy.data.objects[k.piece_name(variant, module, piece, lod)]


def build_all(bake=True):
    col = collection(KIT)
    for variant in k.VARIANTS:
        for module in k.MODULES:
            root = bpy.data.objects.get(root_name(variant, module))
            if root is None:
                root = bpy.data.objects.new(root_name(variant, module), None)
                col.objects.link(root)
            for lod in (0, 1):
                for piece in k.pieces(lod):
                    k.build_piece(variant, module, piece, lod, col, parent=root)
            if bake:
                for lod in (0, 1):
                    mb.bake_ao(obj(variant, module, "Ground", lod), obj(variant, module, "SnowBank", lod))
                    mb.bake_ao(obj(variant, module, "Roof", lod), obj(variant, module, "SnowCap", lod), ground=False)
                    for guest in (k.GUESTS if lod == 0 else ("Guest",)):
                        mb.bake_ao(obj(variant, module, guest, lod), None, ground=False)
    return len(col.objects)


def group_of(module):
    return "Section" if module == "Section" else "EndCap" if module.startswith("EndCap") else "Entrance"


def budget(piece, module):
    piece = "Guest" if piece in k.GUESTS else piece
    return BUDGET.get((piece, group_of(module))) or BUDGET[(piece, None)]


def _joint_profile(o, origin, back):
    """(d along the joint face, z) of every vertex on the joint plane, rounded to 1 mm."""
    n = Vector((-back.y, back.x))
    out = set()
    for v in o.data.vertices:
        p = Vector((v.co.x, v.co.y)) - origin
        if abs(p.dot(n)) < 1e-3:
            out.add((round(p.dot(back), 3), round(v.co.z, 3)))
    return out


def _data_ok(o):
    """Both UV sets, the AO colour and a material per used slot (design D6)."""
    me = o.data
    names = [uv.name for uv in me.uv_layers]
    return names[:2] == ["UVMap", mb.DETAIL_UV] and me.color_attributes.get(mb.AO_COLOUR) is not None


def hotel_total(variant, size, angled, lod, heavy=True, guest="mix"):
    """Triangles of the widest hotel of a size: every module's Ground, Guest per guest floor (the assembler's
    variant mix, or the worst variant), Roof, and with `heavy` its SnowCap and SnowBank."""
    floors = STORIES[size] - 1
    n = WIDEST[size]
    total = 0
    tri = {}

    def t(module, piece):
        key = (module, piece)
        if key not in tri:
            tri[key] = mb.triangles(obj(variant, module, piece, lod))
        return tri[key]

    for i, (module, _, _) in enumerate(k.layout(n, n, angled)):
        total += t(module, "Ground") + t(module, "Roof")
        if heavy:
            total += t(module, "SnowCap") + t(module, "SnowBank")
        if lod > 0:
            total += floors * t(module, "Guest")
        elif guest == "worst":
            total += floors * max(t(module, g) for g in k.GUESTS)
        else:
            total += sum(t(module, g) for g in k.guest_variants(1234, i, floors))
    return total


def report(path=None):
    lines, ok = [], True
    for variant in k.VARIANTS:
        for module in k.MODULES:
            for piece in k.PIECES:
                o0 = obj(variant, module, piece, 0)
                base = "Guest" if piece in k.GUESTS else piece
                o1 = obj(variant, module, base, 1)
                t0, t1 = mb.triangles(o0), mb.triangles(o1)
                b = budget(piece, module)
                good = t0 <= b and t1 <= 0.25 * t0 and _data_ok(o0) and _data_ok(o1)
                untagged = sum(mb.untagged_report(o0)) + sum(mb.untagged_report(o1))
                good &= untagged == 0
                height = ""
                if piece in ("Ground",) + k.GUESTS:
                    want = k.GROUND_H if piece == "Ground" else k.GUEST_H
                    zs = [v.co.z for v in o0.data.vertices]
                    walls = max(z for z in zs if z <= want + 1e-4)
                    good &= abs(walls - want) < 1e-4
                    height = f" walls {walls:.2f} m"
                ok &= good
                lines.append(f"{o0.name:44s} LOD0 {t0:5d} / {b:5d}  LOD1 {t1:4d} ({t1 / max(t0, 1):.0%}){height}"
                             f"{'' if not untagged else f'  {untagged} untagged'}  {'ok' if good else 'OVER'}")
    # Joint profiles: every pair of neighbouring modules gives the same points on their shared joint plane.
    pairs = [("Section", "Section"), ("EndCapLeft", "Section"), ("Section", "EndCapRight"), ("EndCapLeft", "EntranceStraight"),
             ("EntranceStraight", "Section"), ("EntranceStraight", "EndCapRight"), ("Section", "EntranceAngled"),
             ("EntranceAngled", "Section"), ("EndCapLeft", "EntranceAngled"), ("EntranceAngled", "EndCapRight")]
    compared = 0
    for variant in k.VARIANTS:
        for lod in (0, 1):
            for piece in k.pieces(lod):
                for left, right in pairs:
                    fl, fr = k.Frame(left), k.Frame(right)
                    a = _joint_profile(obj(variant, left, piece, lod), fl.OR, fl.bR)
                    # Guest variants differ only in balcony props: compare each with the neighbour's plain Guest too.
                    rights = [piece] + (["Guest"] if piece in k.GUESTS[1:] else [])
                    for rp in rights:
                        b = _joint_profile(obj(variant, right, rp, lod), fr.OL, fr.bL)
                        compared += 1
                        if a != b:
                            ok = False
                            lines.append(f"JOINT MISMATCH {variant} {piece}|{rp} LOD{lod} {left}|{right}: "
                                         f"only left {sorted(a - b)[:4]} only right {sorted(b - a)[:4]}")
    lines.append(f"joint profiles compared: {compared} (10 module pairs x 2 variants x every piece and LOD, Guest "
                 f"variants also against the plain Guest)")
    lines.append(f"stories: ground {k.GROUND_H} m, guest {k.GUEST_H} m; Large 20 stories = {k.GROUND_H + 19 * k.GUEST_H:.1f} m")
    for variant in k.VARIANTS:
        for angled in (False, True):
            shape = "Angled" if angled else "Straight"
            mix = hotel_total(variant, "Large", angled, 0)
            worst = hotel_total(variant, "Large", angled, 0, guest="worst")
            lod1 = hotel_total(variant, "Large", angled, 1)
            good = worst <= HOTEL_BUDGET and lod1 <= 0.25 * mix
            ok &= good
            lines.append(f"widest Large {variant} {shape}: LOD0 Heavy {mix:,} (variant mix), {worst:,} (worst variant) "
                         f"/ {HOTEL_BUDGET:,}; LOD1 Heavy {lod1:,} ({lod1 / mix:.0%})  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER OR MISMATCHED")
    text = "\n".join(lines)
    if path:
        with open(path, "w", encoding="utf-8") as fh:
            fh.write(text + "\n")
    return text


# --- review assemblies -------------------------------------------------------------------------------------------


def clear_review():
    col = collection(REVIEW)
    for o in list(col.objects):
        bpy.data.objects.remove(o)
    return col


def assemble(variant, size, left, right, angled, at=(0.0, 0.0), yaw=0.0, lod=0, heavy=False, name="H", parent=None,
             seed=1234):
    """Places linked copies of the kit pieces for one hotel (as HotelAssembler does in Unity)."""
    col = collection(REVIEW)
    guest_floors = STORIES[size] - 1
    world = Matrix.Translation((at[0], at[1], 0)) @ Matrix.Rotation(math.radians(-yaw), 4, "Z")
    placed = []
    for i, (module, pivot, myaw) in enumerate(k.layout(left, right, angled)):
        place = world @ Matrix.Translation((pivot.x, pivot.y, 0)) @ Matrix.Rotation(math.radians(-myaw), 4, "Z")
        guests = k.guest_variants(seed, i, guest_floors) if lod == 0 else ["Guest"] * guest_floors
        stack = [("Ground", 0.0)] + [(g, k.GROUND_H + k.GUEST_H * n) for n, g in enumerate(guests)]
        top = k.GROUND_H + k.GUEST_H * guest_floors
        stack.append(("Roof", top))
        if heavy:
            stack += [("SnowCap", top), ("SnowBank", 0.0)]
        for piece, z in stack:
            src = obj(variant, module, piece, lod)
            o = bpy.data.objects.new(f"{name}_{i}_{piece}_{z:.1f}", src.data)
            o.matrix_world = Matrix.Translation((0, 0, z)) @ place
            col.objects.link(o)
            if parent is not None:
                o.parent = parent
                o.matrix_parent_inverse = parent.matrix_world.inverted()
            placed.append(o)
    return placed


def hide_kit(hidden=True):
    col = bpy.data.collections[KIT]
    col.hide_viewport = col.hide_render = hidden


# --- export ----------------------------------------------------------------------------------------------------


def merge_detail_slots(o):
    """For the export only (as the apartments): every MogulDetail_<kind> slot becomes one MogulDetail_plain slot
    (the kind travels in the AO colour's G; Unity maps every kind to MogulPaletteDetail), the roof stays slot 0.
    Returns what restore_slots needs."""
    mesh = o.data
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


def restore_slots(o, saved):
    mats, indices = saved
    mesh = o.data
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, i in zip(mesh.polygons, indices):
        p.material_index = i


def export_all():
    hide_kit(False)
    paths = []
    for variant in k.VARIANTS:
        for module in k.MODULES:
            root = bpy.data.objects[root_name(variant, module)]
            root.location = (0.0, 0.0, 0.0)
            meshes = [c for c in root.children if c.type == "MESH"]
            for c in meshes:
                c.hide_set(False)
                c.hide_render = False
            saved = [merge_detail_slots(c) for c in meshes]
            try:
                lean = mb.NIGHT_LEAN["warm" if variant == "Luxurious" else "default"]
                paths.append(mb.export_fbx(root.name, os.path.join("Buildings", "Hotels"), night_lean=lean))
            finally:
                for c, s in zip(meshes, saved):
                    restore_slots(c, s)
    return paths


def main(argv):
    build_all(bake="--no-bake" not in argv)
    text = report(os.path.join(HERE, "report.txt"))
    print(text)
    if "--export" in argv:
        export_all()
    if "--review" in argv:
        import review_hotels
        review_hotels.review_all(argv)
    if "--save" in argv:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "hotels.blend"))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
