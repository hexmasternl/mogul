"""Headless check of mogul_blender.finish and split_snow (game-art-detail-foundation 1.3).

    blender --background --factory-startup --python art/blender/test/verify_finish.py

A 2 x 3 x 4 m box with a different kind per side: the Detail UV of every face spans the face's size in metres
along the dominant-axis plane, G of the AO colour holds the kind index, R = 1, and every kind has its material.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import mogul_blender as mb  # noqa: E402
import detail_kit as dk  # noqa: E402

failures = []


def check(cond, msg):
    print(("ok   " if cond else "FAIL ") + msg)
    if not cond:
        failures.append(msg)


sides = {"+x": ("timber", "planks_h"), "-x": ("plaster", "plaster"), "+y": ("timber-light", "planks_v"),
         "-y": ("steel", "metal"), "+z": ("slate", "shingle", True), "-z": ("glass", "glass")}
bm = dk.new_bmesh()
dk.gbox(bm, (0, 0, 0), (2, 3, 4), ("timber", "plain"), step=None, over=sides)
dk.roof_cap(bm, 10, 0, 4, 4, 2, lod=1)                              # snow
dk.icicles(bm, (10, -3, 2), (12, -3, 2), seed=1)                    # ice
obj = dk.to_object(bm, "FinishTest_LOD0")
report = mb.finish(obj)
print(report)
me = obj.data
check([l.name for l in me.uv_layers][:2] == ["UVMap", "Detail"], f"UV sets {[l.name for l in me.uv_layers]}")
ao = me.color_attributes.get("AO")
check(ao is not None and ao.domain == "CORNER", "AO corner colour")
uv0, uv1 = me.uv_layers["UVMap"], me.uv_layers["Detail"]
expect_span = {"+x": (3, 4), "-x": (3, 4), "+y": (2, 4), "-y": (2, 4), "+z": (2, 3), "-z": (2, 3)}
for poly in me.polygons[:6]:
    n = poly.normal
    key = ("+" if max(n, key=abs) > 0 else "-") + "xyz"[max(range(3), key=lambda i: abs(n[i]))]
    us = [uv1.data[li].uv for li in poly.loop_indices]
    span = (round(max(u.x for u in us) - min(u.x for u in us), 4), round(max(u.y for u in us) - min(u.y for u in us), 4))
    check(span == expect_span[key], f"{key} Detail span {span} m == {expect_span[key]}")
    swatch, kind = sides[key][0], sides[key][1]
    gs = {round(ao.data[li].color[1] * 255, 3) for li in poly.loop_indices}
    rs = {ao.data[li].color[0] for li in poly.loop_indices}
    check(gs == {mb.kind_index(kind)} and rs == {1.0}, f"{key} G = {gs} == {mb.kind_index(kind)} ({kind}), R = {rs}")
    su = mb.swatch_uv(swatch)
    check(all(abs(uv0.data[li].uv.x - su[0]) < 1e-6 and abs(uv0.data[li].uv.y - su[1]) < 1e-6
              for li in poly.loop_indices), f"{key} UVMap on {swatch}")
    mat = me.materials[poly.material_index].name
    want = "MogulDetailRoof" if len(sides[key]) > 2 else f"MogulDetail_{kind}"
    check(mat == want, f"{key} material {mat} == {want}")
# a sloped roof face facing -Y: v runs up the slope
check(mb.detail_uv((0, -0.42, 0.9), (1.0, -2.0, 5.0)) == (1.0, -2.0), "slope to -Y: u = x, v = y")
check(mb.detail_uv((0.42, 0, 0.9), (1.0, -2.0, 5.0)) == (-2.0, -1.0), "slope to +X: u = y, v = -x")
cap = mb.split_snow(obj)
check(cap is not None and cap.name == "FinishTest_SnowCap_LOD0", f"snow cap {cap and cap.name}")
check(len(obj.data.polygons) == 6, f"body keeps the 6 box faces ({len(obj.data.polygons)})")
kinds = {mb.KIND_NAMES[a.value - 1] for a in cap.data.attributes["mogul_kind"].data}
check(kinds == {"snow", "ice"}, f"cap kinds {kinds}")
check({m.name for m in cap.data.materials} == {"MogulDetail_snow", "MogulDetail_ice"},
      f"cap materials {[m.name for m in cap.data.materials]}")
check(len(obj.data.materials) == 6, f"body materials {[m.name for m in obj.data.materials]}")
# untagged and unknown kinds
bm = dk.new_bmesh()
dk.gbox(bm, (0, 0, 0), (1, 1, 1), ("timber", "no-such-kind"), step=None)
o2 = dk.to_object(bm, "Unknown")
r2 = mb.finish(o2)
check(r2["unknown"] == 6 and o2.data.materials[0].name == "MogulDetail_plain", f"unknown kinds report {r2}")
for kind in mb.KIND_NAMES:  # every kind's review material builds
    mat = mb.detail_material(kind)
    check(any(n.type == "BSDF_PRINCIPLED" for n in mat.node_tree.nodes), f"material {mat.name} builds")
print("RESULT", "FAIL" if failures else "OK", len(failures))
sys.exit(1 if failures else 0)
