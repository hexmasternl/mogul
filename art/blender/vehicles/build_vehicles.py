"""Regenerates art/blender/vehicles/vehicles.blend, its report, the review set and the vehicle FBX exports
(game-art-detail-service-vehicles tasks 2.1-2.10).

Headless:
    blender -b --factory-startup --python art/blender/vehicles/build_vehicles.py -- [--no-render] [--no-export]
        [--no-bake] [--old <folder with the old Vehicle_*.fbx>]

Writes report.txt (sizes, markers, triangles against the §5 budgets incl. the lamp objects) and, per vehicle,
review/<Name>/: the foundation's review set (game camera 40 / 150 / 350 m with true-pixel crops, close front and back
next to the old model, thumbnail, night 150 m and close with the lamps off) plus lamps_day.png (riding at noon, lamps
lit), lamps_night_on.png / lamps_night_off.png (21:00, close) and, for the sled, sled_above.png.
The worker seated on the snowmobile is rendered by art/blender/characters/staff/review_staff.py on the exported FBX.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
if ART not in sys.path:
    sys.path.insert(0, ART)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import review_kit as rk  # noqa: E402
import vehicles as v  # noqa: E402

BLEND = os.path.join(HERE, "vehicles.blend")
REVIEW = os.path.join(HERE, "review")


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)


def import_old(folder, name):
    """The old model (FBX) as `<name>_old`, turned back to the build frame, beside the new one."""
    path = os.path.join(folder, name + ".fbx")
    if not os.path.exists(path):
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    root = next(o for o in new if o.parent is None)
    root.name = name + "_old"
    root.rotation_euler.z += math.pi
    for o in new:
        if o is not root:  # "Vehicle_X_LOD0.001" -> "Vehicle_X_old_LOD0" (review_kit reads the LOD from the suffix)
            o.name = o.name.split(".")[0].replace("_LOD", "_old_LOD")
        o.hide_render = o.type != "MESH" or not o.name.split(".")[0].endswith("_LOD0")
    for o in new:
        if o.type == "MESH":  # the imported palette material lost its texture path: the shared one
            o.data.materials.clear()
            o.data.materials.append(v.mb.palette_material())
    return root


def lamp_material():
    """Review stand-in for the game's VehicleLamp: the palette colour as emission."""
    mat = bpy.data.materials.get("VehicleLampReview")
    if mat is not None:
        return mat
    mat = bpy.data.materials.new("VehicleLampReview")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(v.mb.PALETTE_PNG, check_existing=True)
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 2.5  # keeps the amber beacon amber (design review)
    return mat


def set_lamps(root, lit, saved):
    for o in root.children:
        if o.type == "MESH" and "_Lamps_" in o.name:
            if o.name not in saved:
                saved[o.name] = list(o.data.materials)
            o.data.materials.clear()
            for m in ([lamp_material()] if lit else saved[o.name]):
                o.data.materials.append(m)
            if lit:
                for p in o.data.polygons:
                    p.material_index = 0


def lamp_views(root, folder):
    """Close views with the lamps lit at noon and at 21:00, unlit at 21:00; the sled from above."""
    scene = bpy.context.scene
    saved = rk._Saved(scene)
    mats = {}
    out = {}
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
        set_lamps(root, True, mats)
        rk._aim(cam, eye, centre, rk.CLOSE_FOV, rk.CLOSE_FRAME)
        out["lamps_day"] = rk._render(os.path.join(folder, "lamps_day.png"))
        if root.name == v.SLED:
            rk._aim(cam, centre + Vector((0.0, 0.01, 1.15 * d)), centre, rk.CLOSE_FOV, rk.CLOSE_FRAME)  # whole sled
            out["sled_above"] = rk._render(os.path.join(folder, "sled_above.png"))
        sun.data.energy = rk.MOON_STRENGTH
        sun.data.color = rk.MOON_COLOUR
        sun.rotation_euler = Vector((-0.6, 0.5, -0.62)).normalized().to_track_quat("-Z", "Y").to_euler()
        scene.world = rk._world("MogulReviewNight", rk.NIGHT_SKY, rk.NIGHT_SKY_STRENGTH)
        rk._aim(cam, eye, centre, rk.CLOSE_FOV, rk.CLOSE_FRAME)
        out["lamps_night_on"] = rk._render(os.path.join(folder, "lamps_night_on.png"))
        set_lamps(root, False, mats)
        out["lamps_night_off"] = rk._render(os.path.join(folder, "lamps_night_off.png"))
    finally:
        set_lamps(root, False, mats)
        rk._remove_stage()
        saved.restore()
    return out


def render_reviews(old_folder):
    os.makedirs(REVIEW, exist_ok=True)
    for name in v.NAMES:
        old = import_old(old_folder, name if name != v.WINCH else v.GROOMER) if old_folder else None
        folder = os.path.join(REVIEW, name)
        out = rk.review(bpy.data.objects[name], v.ELEMENT[name], old=old, folder=folder, glow=False)
        out.update(lamp_views(bpy.data.objects[name], folder))
        print("REVIEW", name, sorted(k for k in out if not k.endswith("pixels")))
        if old is not None:
            for o in [old, *old.children_recursive]:
                bpy.data.objects.remove(o, do_unlink=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    reset_scene()
    v.build_all(bake="--no-bake" not in args)
    report = v.report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(report + "\n")
    print("REPORT\n" + report)
    if "--no-render" not in args:
        render_reviews(args[args.index("--old") + 1] if "--old" in args else None)
    if "--no-export" not in args:
        print("EXPORTS", v.export_all())
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print("SAVED", BLEND)


main()
