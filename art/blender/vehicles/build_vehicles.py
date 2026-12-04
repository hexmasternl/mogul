"""Regenerates art/blender/vehicles/vehicles.blend, its report, review render and the vehicle FBX exports
(game-play-build-service-buildings task 3.2).

Headless:
    blender -b --factory-startup --python art/blender/vehicles/build_vehicles.py [-- --no-export]
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
for p in (ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bpy  # noqa: E402

import apartment_kit as k  # noqa: E402  (review stage and camera helpers)
import vehicles as v  # noqa: E402

BLEND = os.path.join(HERE, "vehicles.blend")


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)


def render_review():
    """LOD0 of the three vehicles side by side (front-left three-quarter), LOD1 copies behind them."""
    k.review_stage(size=200.0)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    col = v.collection()
    review = bpy.data.collections.new("VehicleReview")
    scene.collection.children.link(review)
    for i, name in enumerate(v.NAMES):
        src = bpy.data.objects[f"{name}_LOD1"]
        o = bpy.data.objects.new(f"{name}_LOD1_review", src.data)
        o.location = (i * 8.0, 12.0, 0.0)
        review.objects.link(o)
    v.show(0)
    out = [k.render_review(os.path.join(HERE, "vehicles_review.png"), (-9.0, -20.0, 11.0), (8.5, 3.0, 0.8), lens=32,
                           resolution=(1800, 1000))]
    out.append(k.render_review(os.path.join(HERE, "vehicles_side.png"), (-24.0, 0.0, 2.5), (0.0, 0.0, 1.2), lens=40,
                               resolution=(1800, 700)))
    # From above at the default game camera pitch (42°): the sled must read in rescue orange.
    out.append(k.render_review(os.path.join(HERE, "vehicles_game_camera.png"), (8.0, -60.0, 54.0), (8.0, 4.0, 0.5),
                               lens=60, resolution=(1600, 900)))
    bpy.data.objects.remove(bpy.data.objects["ReviewCamera"], do_unlink=True)
    for o in list(review.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(review)
    return out


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    reset_scene()
    print(v.build_all())
    report = v.report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(report + "\n")
    print("REPORT\n" + report)
    if "--no-render" not in args:
        print("RENDERS", render_review())
    if "--no-export" not in args:
        print("EXPORTS", v.export_all())
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print("SAVED", BLEND)


main()
