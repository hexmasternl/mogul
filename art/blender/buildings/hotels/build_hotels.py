"""The hotel kits (assets-hotel-assets design §3), built from hotel_kit, with the report, review renders and export.

Run inside Blender with art/blender and art/blender/buildings/hotels on sys.path:
    import build_hotels as bh; bh.build_all(); print(bh.report()); bh.export_all()

Each variant x module is an empty "Hotel_{Variant}_{Module}" with eight mesh children:
    Hotel_{Variant}_{Module}_{Ground|Guest|Roof|SnowCap}_{0|1}      (LOD 0 / 1)
named without a _LOD suffix so Unity makes no LODGroup; the HotelAssembler merges them per hotel instead.
"""
import math
import os

import bpy
from mathutils import Matrix, Vector

import hotel_kit as k
import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = "HotelKit"
REVIEW = "HotelReview"
BUDGET = {  # LOD0 triangles per piece (design §3); LOD1 within 25% of LOD0
    ("Guest", "Section"): 300, ("Guest", "EndCap"): 350, ("Guest", "Entrance"): 350,
    ("Ground", "Section"): 600, ("Ground", "EndCap"): 600, ("Ground", "Entrance"): 1200,
    ("Roof", None): 250, ("SnowCap", None): 200,
}
STORIES = {"Small": 4, "Medium": 8, "Large": 20}


def collection(name, hidden=False):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def root_name(variant, module):
    return f"Hotel_{variant}_{module}"


def build_all():
    col = collection(KIT)
    for variant in k.VARIANTS:
        for module in k.MODULES:
            root = bpy.data.objects.get(root_name(variant, module))
            if root is None:
                root = bpy.data.objects.new(root_name(variant, module), None)
                col.objects.link(root)
            for piece in k.PIECES:
                for lod in (0, 1):
                    obj = k.build_piece(variant, module, piece, lod, col)
                    obj.parent = root
    return len(col.objects)


def budget(piece, module):
    group = "Section" if module == "Section" else "EndCap" if module.startswith("EndCap") else "Entrance"
    return BUDGET.get((piece, group)) or BUDGET[(piece, None)]


def _joint_profile(obj, origin, back):
    """(d along the joint face, z) of every vertex on the joint plane, rounded to 1 mm."""
    n = Vector((-back.y, back.x))
    out = set()
    for v in obj.data.vertices:
        p = Vector((v.co.x, v.co.y)) - origin
        if abs(p.dot(n)) < 1e-3:
            out.add((round(p.dot(back), 3), round(v.co.z, 3)))
    return out


def report():
    lines, ok = [], True
    for variant in k.VARIANTS:
        for module in k.MODULES:
            for piece in k.PIECES:
                o0 = bpy.data.objects[k.piece_name(variant, module, piece, 0)]
                o1 = bpy.data.objects[k.piece_name(variant, module, piece, 1)]
                t0, t1 = mb.triangles(o0), mb.triangles(o1)
                b = budget(piece, module)
                zs = [v.co.z for v in o0.data.vertices]
                good = t0 <= b and t1 <= 0.25 * t0
                height = ""
                if piece in ("Ground", "Guest"):
                    walls = max(z for z in zs if z <= (k.GROUND_H if piece == "Ground" else k.GUEST_H) + 1e-4)
                    want = k.GROUND_H if piece == "Ground" else k.GUEST_H
                    good &= abs(walls - want) < 1e-4
                    height = f" walls {walls:.2f} m"
                ok &= good
                lines.append(f"{o0.name:44s} LOD0 {t0:4d} / {b:4d}  LOD1 {t1:3d} ({t1 / max(t0, 1):.0%}){height}  {'ok' if good else 'OVER'}")
    # Joint profiles: every pair of neighbouring modules gives the same points on their shared joint plane.
    pairs = [("Section", "Section"), ("EndCapLeft", "Section"), ("Section", "EndCapRight"), ("EndCapLeft", "EntranceStraight"),
             ("EntranceStraight", "Section"), ("EntranceStraight", "EndCapRight"), ("Section", "EntranceAngled"),
             ("EntranceAngled", "Section"), ("EndCapLeft", "EntranceAngled"), ("EntranceAngled", "EndCapRight")]
    for variant in k.VARIANTS:
        for piece in k.PIECES:
            for lod in (0, 1):
                for left, right in pairs:
                    fl, fr = k.Frame(left), k.Frame(right)
                    a = _joint_profile(bpy.data.objects[k.piece_name(variant, left, piece, lod)], fl.OR, fl.bR)
                    b = _joint_profile(bpy.data.objects[k.piece_name(variant, right, piece, lod)], fr.OL, fr.bL)
                    if a != b:
                        ok = False
                        lines.append(f"JOINT MISMATCH {variant} {piece} LOD{lod} {left}|{right}: "
                                     f"only left {sorted(a - b)[:4]} only right {sorted(b - a)[:4]}")
    lines.append(f"joint profiles compared: {len(pairs)} module pairs x {len(k.VARIANTS)} variants x 4 pieces x 2 LODs")
    lines.append(f"stories: ground {k.GROUND_H} m, guest {k.GUEST_H} m; Large 20 stories = {k.GROUND_H + 19 * k.GUEST_H:.1f} m")
    lines.append("ALL OK" if ok else "SOME OVER OR MISMATCHED")
    return "\n".join(lines)


# --- review assemblies -------------------------------------------------------------------------------------------


def clear_review():
    col = collection(REVIEW)
    for o in list(col.objects):
        bpy.data.objects.remove(o)
    return col


def assemble(variant, size, left, right, angled, at=(0.0, 0.0), yaw=0.0, lod=0, heavy=False, name="H"):
    """Places linked copies of the kit pieces for one hotel (as HotelAssembler does in Unity)."""
    col = collection(REVIEW)
    guest_floors = STORIES[size] - 1
    world = Matrix.Translation((at[0], at[1], 0)) @ Matrix.Rotation(math.radians(-yaw), 4, "Z")
    for i, (module, pivot, myaw) in enumerate(k.layout(left, right, angled)):
        place = world @ Matrix.Translation((pivot.x, pivot.y, 0)) @ Matrix.Rotation(math.radians(-myaw), 4, "Z")
        stack = [("Ground", 0.0)] + [("Guest", k.GROUND_H + k.GUEST_H * n) for n in range(guest_floors)]
        top = k.GROUND_H + k.GUEST_H * guest_floors
        stack.append(("Roof", top))
        if heavy:
            stack.append(("SnowCap", top))
        for piece, z in stack:
            src = bpy.data.objects[k.piece_name(variant, module, piece, lod)]
            o = bpy.data.objects.new(f"{name}_{i}_{piece}_{z:.1f}", src.data)
            o.matrix_world = Matrix.Translation((0, 0, z)) @ place
            col.objects.link(o)


def set_roof_look(snow):
    """Review only: the roof slot white (Moderate and up) or slate (None); Unity swaps the real materials."""
    mat = k.roof_material()
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    if snow:
        bsdf.inputs["Base Color"].default_value = (0.92, 0.95, 1.0, 1.0)


def hide_kit(hidden=True):
    col = bpy.data.collections[KIT]
    col.hide_viewport = col.hide_render = hidden


# --- export ----------------------------------------------------------------------------------------------------


def export_all():
    hide_kit(False)
    paths = []
    for variant in k.VARIANTS:
        for module in k.MODULES:
            root = bpy.data.objects[root_name(variant, module)]
            root.location = (0.0, 0.0, 0.0)
            for c in root.children:
                c.hide_set(False)
            paths.append(mb.export_fbx(root.name, os.path.join("Buildings", "Hotels")))
    return paths
