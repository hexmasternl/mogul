"""Levels of detail and materials of every ski school model (assets-ski-school task 3.4), from the saved .blend files.

Headless:  blender -b --factory-startup --python art/blender/services/ski-school/report_lods.py
Writes lod_report.txt: per asset the triangles of LOD0, LOD1 (and its share of LOD0, max 30 %) and the distant
level, and the materials used (only MogulPalette and the shared MogulBuildingRoof slot are allowed).
The school's distant level is the 12-triangle impostor baked in Unity; the props have none (the body's two quads
stand for figure and prop).
"""
import os

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
FILES = ("garden.blend", "school.blend")   # instructors are staff figures now (game-art-detail-staff-uniforms 3.2)
ROOTS = ("SkiGarden", "SkiSchool")
ALLOWED = {"MogulDetailRoof"}  # plus every MogulDetail_<kind> (game-art-detail-ski-school)


def tris(objs):
    total = 0
    for o in objs:
        o.data.calc_loop_triangles()
        total += len(o.data.loop_triangles)
    return total


lines, ok = [], True
for blend in FILES:
    bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, blend))
    for name in ROOTS:
        root = bpy.data.objects.get(name)
        if root is None:
            continue
        lods = [[c for c in root.children if c.type == "MESH" and c.name.endswith(f"_LOD{i}")] for i in range(3)]
        t = [tris(level) for level in lods]
        mats = sorted({m.name for level in lods for o in level for m in o.data.materials if m})
        share = t[1] / t[0]
        distant = f"{t[2]}" if lods[2] else ("impostor (Unity, 12)" if name == "SkiSchool" else "none (body quads)")
        good = share <= 0.30 and all(m in ALLOWED or m.startswith("MogulDetail_") for m in mats)
        ok &= good
        lines.append(f"{name:18s} LOD0 {t[0]:5d}  LOD1 {t[1]:4d} ({share:4.0%} of LOD0)  distant {distant:22s}"
                     f"  materials {', '.join(mats)}  {'ok' if good else 'CHECK'}")
lines.append("ALL OK" if ok else "SOME CHECK")
with open(os.path.join(HERE, "lod_report.txt"), "w", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
print("\n".join(lines))
