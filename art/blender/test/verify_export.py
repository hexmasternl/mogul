"""Headless check of mogul_blender.export_fbx on a finished model (game-art-detail-foundation 1.5).

    blender --background --factory-startup --python art/blender/test/verify_export.py

Exports a finished, glazed test model to a temporary folder, imports the FBX again and checks that it has the UV
sets UVMap, Detail, NightLight and NightPane in that order and the AO colour, all with unchanged values; and that untagged
faces are reported.
"""
import os
import sys
import tempfile

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import mogul_blender as mb  # noqa: E402
import detail_kit as dk  # noqa: E402

failures = []


def check(cond, msg):
    print(("ok   " if cond else "FAIL ") + msg)
    if not cond:
        failures.append(msg)


root = bpy.data.objects.new("ExportTest", None)
bpy.context.scene.collection.objects.link(root)
bm = dk.new_bmesh()
dk.wall(bm, "front", 0.0, 0.0, 4.0, 0.0, 3.0, [(2.0, 1.1, 1.1, 2.4)], ("timber", "planks_h"))
dk.window(bm, "front", 0.0, 2.0, 1.1)
lamp = dk.lantern(bm, "front", 0.0, 3.3, z=2.0)
dk.light_pool(bm, (3.3, -1.1, 0.0), 1.25, lamp)
dk.gbox(bm, (0, 0, 0), (4, 3, 0.2), ("concrete", "plaster"), step=1.0)
body = dk.to_object(bm, "ExportTest_LOD0", root)
mb.finish(body)
ao = body.data.color_attributes["AO"]
for li in range(len(body.data.loops)):  # known, varied AO values (as a bake would leave them)
    c = ao.data[li].color
    ao.data[li].color = (0.3 + 0.7 * ((li * 37) % 101) / 100.0, c[1], 0.0, 1.0)


def channels(obj):
    me = obj.data
    out = {}
    for layer in me.uv_layers:
        out[layer.name] = [tuple(round(x, 4) for x in d.uv) for d in layer.data]
    col = me.color_attributes.get("AO") or (me.color_attributes[0] if len(me.color_attributes) else None)
    if col is not None:
        out["AO"] = [tuple(round(x, 3) for x in col.data[i].color) for i in range(len(me.loops))]
    return out


# expected NightLight: what tag_glazing writes
mb.tag_glazing(body)
before = channels(body)
mb.untag_glazing(body)
check(list(before)[:4] == ["UVMap", "Detail", "NightLight", "NightPane"], f"layer order before export {list(before)}")
glass = sum(1 for uv in before["NightLight"] if uv[0] > 0)
check(glass > 0, f"glazing corners carry a seed ({glass})")
codes = {round(uv[1], 3) for uv in before["NightLight"] if uv[0] > 0}
check(codes == {1.5, 2.5, 3.5}, f"window, lantern and pool are night kinds 1, 2, 3 with lean 0 ({codes})")
lamp_seeds = {uv[0] for uv in before["NightLight"] if uv[1] in (2.5, 3.5)}
check(len(lamp_seeds) == 1, f"the pool carries its lantern's seed ({lamp_seeds})")
pool = [before["NightPane"][i] for i, uv in enumerate(before["NightLight"]) if uv[1] == 3.5]
check(min(p[0] for p in pool) == 0.0 and max(p[0] for p in pool) == 1.0 and (0.5, 0.5) in pool,
      "the pool's pane runs from the rim (0, 1) to its centre (0.5, 0.5)")
panes = [before["NightPane"][i] for i, uv in enumerate(before["NightLight"]) if uv[1] == 1.5]
check(min(p[0] for p in panes) == 0.0 and max(p[0] for p in panes) == 1.0 and max(p[1] for p in panes) == 1.0,
      "the pane spans 0..1 across the glass")

folder = tempfile.mkdtemp(prefix="mogul_export_")
path = mb.export_fbx("ExportTest", "Test", folder=folder)
check("NightLight" not in body.data.uv_layers and "NightPane" not in body.data.uv_layers, "night layers removed after the export")
bpy.ops.import_scene.fbx(filepath=path, colors_type="LINEAR")
imported = next(o for o in bpy.context.selected_objects if o.type == "MESH")
after = channels(imported)
print("imported layers", list(after))
check([l.name for l in imported.data.uv_layers] == ["UVMap", "Detail", "NightLight", "NightPane"],
      f"imported UV sets {[l.name for l in imported.data.uv_layers]}")
check(len(imported.data.color_attributes) == 1, f"imported colours {[c.name for c in imported.data.color_attributes]}")
for name in ("UVMap", "Detail", "NightLight", "NightPane", "AO"):
    same = name in after and (after[name] == before[name] or sorted(after[name]) == sorted(before[name]))
    check(same, f"{name} values unchanged ({len(before[name])} corners)")

# unconverted models: NightLight in UV1, kind 1 and the pane centre
bpy.ops.mesh.primitive_plane_add(size=1.0)
plain = bpy.context.active_object
mb.paint(plain, "glass")
mb.tag_glazing(plain)
old = channels(plain)
mb.untag_glazing(plain)
check(list(old) == ["UVMap", "NightLight", "NightPane"], f"unconverted layer order {list(old)}")
check(all(uv[1] == 1.5 for uv in old["NightLight"]), "unconverted glazing is kind 1")
check(all(p == (0.5, 0.5) for p in old["NightPane"]), "unconverted pane is the centre")

# untagged faces are reported
bm = dk.new_bmesh()
dk.gbox(bm, (0, 0, 0), (1, 1, 1), ("timber", "plain"), step=None)
bm.faces.new([bm.verts.new(p) for p in ((2, 0, 0), (3, 0, 0), (3, 1, 0))])
loose = dk.to_object(bm, "Untagged")
check(mb.untagged_report(loose) == (1, 0), f"untagged report {mb.untagged_report(loose)}")
print("RESULT", "FAIL" if failures else "OK", len(failures))
sys.exit(1 if failures else 0)
