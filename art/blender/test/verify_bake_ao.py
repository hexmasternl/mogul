"""Headless check of mogul_blender.bake_ao on a pilot-sized hut (game-art-detail-foundation 1.4).

    blender --background --factory-startup --python art/blender/test/verify_bake_ao.py

The hut is the pilot's size (12 x 9 m, eaves at 3.0 m, pitch 25 degrees, 1.0 m overhang) with a Heavy cap and
banks. Checks: AO within 0.3-1.0, the body's mean before the remap 0.55-0.6, snow on snow 1.0, the G channel (kind)
untouched, and the render settings restored.
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import mogul_blender as mb  # noqa: E402
import detail_kit as dk  # noqa: E402

W, D, EAVE, PITCH, OVER, ROOF_T = 12.0, 9.0, 3.0, 25.0, 1.0, 0.22
failures = []


def check(cond, msg):
    print(("ok   " if cond else "FAIL ") + msg)
    if not cond:
        failures.append(msg)


def build_hut(lod=0):
    bm = dk.new_bmesh()
    plank, plinth = ("timber", "planks_h"), ("concrete", "plaster")
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    dk.gbox(bm, (x0 - 0.1, y0 - 0.1, 0), (x1 + 0.1, y1 + 0.1, 0.9), plinth, skip=("-z",), step=1.0)
    win = [(-3.5, 1.1, 1.1, 2.4), (3.5, 1.1, 1.1, 2.4)]
    dk.wall(bm, "front", y0, x0, x1, 0.9, EAVE, win + [(0.0, 1.0, 0.9, 3.0 - 0.05)], plank, lod=lod)
    dk.wall(bm, "back", y1, x0, x1, 0.9, EAVE, win, plank, lod=lod)
    t = math.tan(math.radians(PITCH))
    ridge = EAVE + D / 2 * t
    for side, pos in (("left", x0), ("right", x1)):
        dk.wall(bm, side, pos, y0, y1, 0.9, EAVE, [(0.0, 1.0, 1.1, 2.3)], plank, lod=lod)
        dk.wall(bm, side, pos, y0, y1, EAVE, ridge, [(0.0, 0.9, 3.6, 4.5)], ("timber-light", "planks_v"),
                limit=lambda a: EAVE + (D / 2 - abs(a)) * t, lod=lod)
    for a in (-3.5, 3.5):
        for side, pos in (("front", y0), ("back", y1)):
            dk.window(bm, side, pos, a, 1.1, lod=lod)
    dk.door(bm, "front", y0, 0.0, 0.9, lod=lod)
    # roof slabs: from the eave edge (overhang) up to the ridge, 22 cm thick
    half = D / 2 + OVER
    for sgn in (-1, 1):
        normal = (0, sgn * math.sin(math.radians(PITCH)), math.cos(math.radians(PITCH)))
        eave = (0, sgn * half, EAVE - OVER * t + ROOF_T / 2)
        top = (0, 0, ridge + ROOF_T / 2)
        dk._obox(bm, ((eave[0] + top[0]) / 2, eave[1] / 2, (eave[2] + top[2]) / 2),
                 ((1, 0, 0), (0, -sgn * math.cos(math.radians(PITCH)), math.sin(math.radians(PITCH))), normal),
                 (W / 2 + OVER, half / math.cos(math.radians(PITCH)) / 2, ROOF_T / 2), ("timber", "planks_h"),
                 over={"+z": ("slate", "shingle", True)}, step=1.0)
    dk.gbox(bm, (-0.3, 2.0, ridge - 0.5), (0.3, 2.6, ridge + 0.9), ("plaster", "plaster"), step=0.5)
    # Heavy snow: cap, banks, icicles
    dk.roof_cap(bm, 0.0, 0.0, W, D, EAVE, along="x", pitch=PITCH, over_side=OVER, over_gable=OVER,
                thick=ROOF_T, lod=lod, seed=4)
    for sgn in (-1, 1):
        dk.bank(bm, (x0 - 1.0, sgn * (half + 0.45), 0), (x1 + 1.0, sgn * (half + 0.45), 0),
                gaps=[(6.2, 7.8)] if sgn < 0 else (), seed=5 + sgn, lod=lod)
        dk.icicles(bm, (x0 - OVER, sgn * half, EAVE - OVER * t), (x1 + OVER, sgn * half, EAVE - OVER * t), seed=9 + sgn,
                   lod=lod)
    return bm


root = bpy.data.objects.new("AOHut", None)
bpy.context.scene.collection.objects.link(root)
body = dk.to_object(build_hut(), "AOHut_LOD0", root)
mb.finish(body)
cap = mb.split_snow(body)
other = dk.to_object(build_hut(lod=1), "AOHut_LOD1", root)  # must not occlude the LOD0 bake
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.cycles.samples = 7
print(f"triangles body {mb.triangles(body)}, cap {mb.triangles(cap)}")
stats = mb.bake_ao(body, cap)
lo, hi, raw_mean, mean = stats[body.name]
check(0.3 - 1e-6 <= lo and hi <= 1.0 + 1e-6, f"body AO in 0.3-1.0 ({lo:.3f}-{hi:.3f})")
check(0.55 <= raw_mean <= 0.6, f"body mean before the remap 0.55-0.6 ({raw_mean:.3f})")
clo, chi, craw, cmean = stats[cap.name]
check(0.3 - 1e-6 <= clo and chi <= 1.0 + 1e-6, f"cap AO in 0.3-1.0 ({clo:.3f}-{chi:.3f})")
ao = cap.data.color_attributes["AO"]
low = [ao.data[li].color[0] for li in range(len(cap.data.loops))
       if cap.data.vertices[cap.data.loops[li].vertex_index].co.z < mb.SNOW_ON_SNOW_Z]
check(low and all(v == 1.0 for v in low), f"snow on snow 1.0 ({len(low)} corners)")
bao = body.data.color_attributes["AO"]
gs = {round(bao.data[li].color[1] * 255) for li in range(len(body.data.loops))}
check(gs <= {0, 1, 2, 3, 4, 5, 7, 8}, f"G keeps the kinds {sorted(gs)}")
check(scene.render.engine == "BLENDER_EEVEE" and scene.cycles.samples == 7, "render settings restored")
check(not other.hide_render and "MogulBakeGround" not in bpy.data.objects, "scene restored")
# the eave shadow: the wall just under the overhang is darker than mid-wall
under = [bao.data[li].color[0] for p in body.data.polygons if abs(p.normal.y + 1) < 1e-3
         for li in p.loop_indices if abs(body.data.vertices[body.data.loops[li].vertex_index].co.z - EAVE) < 0.06
         and abs(body.data.vertices[body.data.loops[li].vertex_index].co.y + D / 2) < 1e-3]
mid = [bao.data[li].color[0] for p in body.data.polygons if abs(p.normal.y + 1) < 1e-3
       for li in p.loop_indices if 1.0 < body.data.vertices[body.data.loops[li].vertex_index].co.z < 2.5
       and abs(body.data.vertices[body.data.loops[li].vertex_index].co.y + D / 2) < 1e-3]
if under and mid:
    check(sum(under) / len(under) < sum(mid) / len(mid),
          f"under the eaves {sum(under) / len(under):.2f} darker than mid-wall {sum(mid) / len(mid):.2f}")
if os.environ.get("MOGUL_SAVE_BLEND"):
    bpy.ops.wm.save_as_mainfile(filepath=os.environ["MOGUL_SAVE_BLEND"])
print("RESULT", "FAIL" if failures else "OK", len(failures))
sys.exit(1 if failures else 0)
