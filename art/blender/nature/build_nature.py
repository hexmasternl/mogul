"""Builds the detailed nature models (game-art-detail-nature tasks 3-5, 7.1): trees (art/blender/trees.py), rocks
(art/blender/rocks.py) and small cover (small_cover.py) with the AO bake, the triangle reports, the tree impostors,
the FBX export into Content/Models/Nature and the review renders.

Headless:
    blender -b --factory-startup --python art/blender/nature/build_nature.py -- [--only trees,rocks,cover]
        [--no-bake] [--no-export] [--no-impostors] [--review] [--preview <png>]
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
for p in (HERE, ART):
    if p not in sys.path:
        sys.path.insert(0, p)
import mogul_blender as mb  # noqa: E402
import nature_kit as nk  # noqa: E402
import trees  # noqa: E402

REPORT = os.path.join(HERE, "report.txt")
REVIEW = os.path.join(HERE, "review")


def _groups(only):
    out = []
    if "trees" in only:
        out.append(("trees", trees, [t[0] for t in trees.TREES]))
    if "rocks" in only:
        import rocks
        out.append(("rocks", rocks, [r[0] for r in rocks.ROCKS]))
    if "cover" in only:
        import small_cover
        out.append(("cover", small_cover, [c[0] for c in small_cover.COVER]))
    return out


def _zero(names):
    """Export frame: every root at the origin, every LOD at its root."""
    for n in names:
        bpy.data.objects[n].location = (0, 0, 0)
        for c in bpy.data.objects[n].children:
            c.location = (0, 0, 0)


def preview(names, path, distance=60.0):
    """A quick Cycles look at the models standing in a row (for iterating on the look)."""
    scene = bpy.context.scene
    nk.light_stage()
    cam = bpy.data.objects.get("PreviewCam") or bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    for o in bpy.data.objects:
        if "_LOD" in o.name and not o.name.endswith("_LOD0"):
            o.hide_render = True
    xs = [bpy.data.objects[n].location.x for n in names]
    mid = (min(xs) + max(xs)) / 2
    distance = max(distance, (max(xs) - min(xs)) * 1.1)
    y0 = bpy.data.objects[names[0]].location.y
    cam.location = (mid, y0 - distance, distance * 0.12)
    cam.rotation_euler = (math.radians(86), 0, 0)
    cam.data.lens = 50
    scene.camera = cam
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.render.film_transparent = False
    scene.render.resolution_x, scene.render.resolution_y = 1600, 420
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = a[a.index("--only") + 1].split(",") if "--only" in a else ["trees", "rocks", "cover"]
    lines = []
    for label, module, names in _groups(only):
        objs = module.build_all()
        if "--no-bake" not in a:
            nk.bake(objs)
        if label == "trees" and "--no-impostors" not in a:
            frames = module.render_impostors()
            module.build_impostors(frames)
        lines.append(module.report())
        if "--preview" in a:
            preview(names, a[a.index("--preview") + 1].replace(".png", f"_{label}.png"))
        if "--review" in a:
            import review_nature
            review_nature.review(label, names, module.element)
        if "--no-export" not in a:
            _zero(names)
            for p in module.export_all():
                print("[mogul] exported", p)
    text = "\n\n".join(lines)
    if "--no-export" not in a:
        with open(REPORT if only == ["trees", "rocks", "cover"] else REPORT.replace(".txt", f"_{'_'.join(only)}.txt"),
                  "w", encoding="utf-8") as fh:
            fh.write(text + "\n")
    print(text)


if __name__ == "__main__":
    main()
