"""Headless check of review_kit (game-art-detail-foundation 4.1).

    blender --background --factory-startup --python art/blender/test/verify_review_kit.py

Builds a small tagged hut with a snow cap and a LOD1, runs the review twice into two folders under the system's temp
directory, and checks: every image of the set is written, the two runs give byte-identical images, the game camera
pitch follows CameraSettings.asset (25 deg at 40 m, 55 deg at 1,800 m), the crops are 4 x the model's pixel size, and
the scene is restored (render settings, camera, world, visibility, no stage objects left).
"""
import hashlib
import os
import sys
import tempfile

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402
import review_kit as rk  # noqa: E402

failures = []


def check(cond, msg):
    print(("ok   " if cond else "FAIL ") + msg)
    if not cond:
        failures.append(msg)


def hut(lod):
    bm = dk.new_bmesh()
    dk.gbox(bm, (-3, -2, 0), (3, 2, 0.6), ("concrete", "plaster"), skip=("-z",), step=1.0 if lod == 0 else 99)
    dk.wall(bm, "front", -2, -3, 3, 0.6, 2.6, [(0.0, 1.0, 1.0, 2.2)], ("timber", "planks_h"), lod=lod)
    dk.wall(bm, "back", 2, -3, 3, 0.6, 2.6, [], ("timber", "planks_h"), lod=lod)
    dk.wall(bm, "left", -3, -2, 2, 0.6, 2.6, [], ("timber", "planks_h"), lod=lod)
    dk.wall(bm, "right", 3, -2, 2, 0.6, 2.6, [], ("timber", "planks_h"), lod=lod)
    dk.window(bm, "front", -2, 0.0, 1.0, lod=lod)
    dk.gbox(bm, (-3.5, -2.5, 2.6), (3.5, 2.5, 2.8), ("slate", "shingle"), step=1.0 if lod == 0 else 99)
    dk.gbox(bm, (-3.5, -2.5, 2.8), (3.5, 2.5, 3.1), ("snow", "snow"), step=1.0 if lod == 0 else 99)
    return bm


root = bpy.data.objects.new("ReviewHut", None)
bpy.context.scene.collection.objects.link(root)
body = dk.to_object(hut(0), "ReviewHut_LOD0", root)
mb.finish(body)
mb.split_snow(body)
low = dk.to_object(hut(1), "ReviewHut_LOD1", root)
mb.finish(low)
mb.split_snow(low)

scene = bpy.context.scene
scene.render.resolution_x, scene.render.resolution_y = 640, 480
camera_before = scene.camera
world_before = scene.world
engine_before = scene.render.engine
view_before = scene.view_settings.view_transform
hidden_before = {o.name: o.hide_render for o in scene.objects}
objects_before = set(o.name for o in bpy.data.objects)

check(abs(rk.game_pitch(40) - 25.0) < 1e-6, f"pitch at 40 m is 25 deg ({rk.game_pitch(40):.2f})")
check(abs(rk.game_pitch(1800) - 55.0) < 1e-6, f"pitch at 1,800 m is 55 deg ({rk.game_pitch(1800):.2f})")
check(30.0 < rk.game_pitch(150) < rk.game_pitch(350) < 45.0,
      f"pitch rises with the distance: 150 m {rk.game_pitch(150):.1f}, 350 m {rk.game_pitch(350):.1f}")

runs = []
for i in range(2):
    folder = os.path.join(tempfile.gettempdir(), f"mogul_review_kit_{i}")
    for f in os.listdir(folder) if os.path.isdir(folder) else []:
        os.remove(os.path.join(folder, f))
    runs.append(rk.review(root, "apartment-small", folder=folder))

expected = ["game_40m", "game_150m", "game_350m", "game_40m_crop", "game_150m_crop", "game_350m_crop",
            "close_front_bare", "close_front_heavy", "close_back_bare", "close_back_heavy", "thumbnail",
            "night_thumbnail", "night_150m", "night_close"]
for key in expected:
    check(os.path.exists(runs[0].get(key, "")), f"{key} written")


def digest(path):
    with open(path, "rb") as fh:
        return hashlib.sha256(fh.read()).hexdigest()


same = [k for k in expected if digest(runs[0][k]) == digest(runs[1][k])]
check(len(same) == len(expected), f"two runs give identical images ({len(same)} of {len(expected)}): "
      f"differing {[k for k in expected if k not in same]}")

for d in rk.GAME_DISTANCES:
    w, h = runs[0][f"game_{d}m_pixels"]
    img = bpy.data.images.load(runs[0][f"game_{d}m_crop"])
    check(tuple(img.size) == (w * rk.CROP_SCALE, h * rk.CROP_SCALE), f"{d} m crop {w} x {h} px enlarged 4 x ({tuple(img.size)})")
    bpy.data.images.remove(img)
thumb = bpy.data.images.load(runs[0]["thumbnail"])
check(tuple(thumb.size) == (512, 512), "thumbnail 512 x 512")
bpy.data.images.remove(thumb)
check("within budget" in runs[0]["triangles"] or "OVER" in runs[0]["triangles"], "triangle report written")

check(scene.camera == camera_before, "camera restored")
check(scene.world == world_before, "world restored")
check(scene.render.engine == engine_before, f"engine restored ({scene.render.engine})")
check(scene.view_settings.view_transform == view_before, "view transform restored")
check((scene.render.resolution_x, scene.render.resolution_y) == (640, 480), "resolution restored")
check(all(bpy.data.objects[n].hide_render == h for n, h in hidden_before.items()), "visibility restored")
check(set(o.name for o in bpy.data.objects) == objects_before, "no stage objects left")
check(bpy.data.collections.get(rk.STAGE) is None, "stage collection removed")

print(f"\n{len(failures)} failure(s)")
sys.exit(1 if failures else 0)
