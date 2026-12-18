"""Headless check of the shared detail kit (game-art-detail-foundation 1.1, 1.2).

    blender --background --factory-startup --python art/blender/test/verify_detail_kit.py

Builds every helper (and every prop) into one bmesh at LOD0 and LOD1 and checks that every face carries a valid
swatch and kind, that no face is degenerate and that the props fit their §8.7 measures. Exits 1 on a failure.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
sys.path.insert(0, HERE)

import mogul_blender as mb  # noqa: E402
import detail_kit as dk  # noqa: E402

failures = []


def check(cond, msg):
    if not cond:
        failures.append(msg)
        print("FAIL", msg)


def build_all(bm, lod):
    plank = ("timber", "planks_h")
    counts = {}

    def run(name, fn):
        n0 = len(bm.faces)
        fn()
        counts[name] = len(bm.faces) - n0
        check(counts[name] > 0, f"{name} LOD{lod} made no faces")

    run("gbox", lambda: dk.gbox(bm, (0, 0, 0), (3.2, 2.0, 0.9), ("concrete", "plaster"), over={"+z": ("timber-dark", "plain")},
                                skip=("-z",), step=1.0 if lod == 0 else None))
    run("cbox", lambda: dk.cbox(bm, (4, 0, 0), (4.18, 0.18, 2.4), ("timber-dark", "plain"), c=0.025, lod=lod))
    run("beam", lambda: dk.beam(bm, (5, 0, 2.0), (5.6, 0, 2.6), 0.12, 0.12, ("timber-dark", "plain"), c=0.02, lod=lod))
    run("tube", lambda: dk.tube(bm, [(6, 0, 3), (9, 0, 3), (9.2, 0, 2.8), (9.2, 0, 0)], 0.065, ("steel", "metal"), 6))
    run("loft", lambda: dk.loft(bm, [[(10 + x, y, 0) for x, y in ((0, 0), (1, 0), (1, 1), (0, 1))],
                                    [(10 + x, y, 1) for x, y in ((0, 0), (1, 0), (1, 1), (0, 1))]], plank))
    openings = [(2.0, 1.1, 1.1, 2.4), (4.5, 1.0, 0.0, 2.1)]
    run("wall", lambda: dk.wall(bm, "front", 0.0, 0.0, 6.0, 0.0, 3.0, openings, plank, lod=lod))
    run("gable", lambda: dk.wall(bm, "left", 0.0, 0.0, 5.0, 3.0, 5.0, [(2.5, 0.9, 3.3, 4.2)], ("timber-light", "planks_v"),
                                 limit=lambda a: 3.0 + 2.5 * 0.466 - abs(a - 2.5) * 0.466, lod=lod))
    seg = []
    run("window", lambda: seg.append(dk.window(bm, "front", 0.0, 2.0, 1.1, lod=lod)))
    run("door", lambda: dk.door(bm, "front", 0.0, 4.5, 0.0, lod=lod))
    run("lantern", lambda: dk.lantern(bm, "front", 0.0, 5.3, lod=lod))
    run("snow_roll", lambda: dk.snow_roll(bm, *seg[0], width=0.16, height=0.09, lod=lod))
    run("roof_cap", lambda: dk.roof_cap(bm, 20.0, 0.0, 12.0, 9.0, 3.0, lod=lod, seed=1))
    if lod == 0:
        run("icicles", lambda: dk.icicles(bm, (13, -5.5, 3.0), (27, -5.5, 3.0), seed=2))
    run("bank", lambda: dk.bank(bm, (13, -7, 0), (27, -7, 0), gaps=[(5.0, 6.5)], seed=3, lod=lod))
    run("roof_tag", lambda: dk.gbox(bm, (30, 0, 0), (32, 2, 0.22), ("slate", "shingle", True), step=None))
    return counts


def verify(lod):
    bm = dk.new_bmesh()
    counts = build_all(bm, lod)
    ls, lk, lr = dk.layers(bm)
    bad = dk.untagged_faces(bm)
    check(not bad, f"LOD{lod}: {len(bad)} untagged faces")
    kinds = {}
    for f in bm.faces:
        tag = dk.get_tag(bm, f)
        check(tag is not None and tag[0] in mb.SWATCHES and tag[1] in mb.KIND_NAMES, f"LOD{lod}: bad tag {tag}")
        if tag:
            kinds[tag[1]] = kinds.get(tag[1], 0) + 1
        check(f.calc_area() > 1e-8, f"LOD{lod}: degenerate face with {len(f.verts)} verts")
    roofs = sum(1 for f in bm.faces if f[lr])
    check(roofs == 6, f"LOD{lod}: expected 6 roof faces, got {roofs}")
    # the tags must survive bm.to_mesh as face attributes
    obj = dk.to_object(bm, f"KitTest_LOD{lod}")
    attrs = obj.data.attributes
    for name in (dk.SWATCH_LAYER, dk.KIND_LAYER, dk.ROOF_LAYER):
        a = attrs.get(name)
        check(a is not None and a.domain == "FACE", f"LOD{lod}: face attribute {name} missing after to_mesh")
    print(f"LOD{lod}: {len(obj.data.polygons)} faces, kinds {kinds}, per helper {counts}")
    return obj


verify(0)
verify(1)
if hasattr(dk, "props"):
    import verify_props  # noqa: E402  (task 1.2)
    failures += verify_props.run(dk)
print("RESULT", "FAIL" if failures else "OK", len(failures))
sys.exit(1 if failures else 0)
