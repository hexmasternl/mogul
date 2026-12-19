"""Builds the 26 food and drink venues at the look-and-feel detail level (game-art-detail-food-and-drink) into
food-and-drink.blend, writes report.txt (parts within the catalogue footprint, triangles per LOD against the group
budgets of design decision 7, name board, three or more identifying props, neon only on the night venues), renders
the review PNGs and exports Venue_<Name>.fbx.

Headless, Blender 5.2 in background mode:
    blender -b --factory-startup --python art/blender/buildings/food-and-drink/build_food_and_drink.py
        [-- --no-export --no-bake --only Venue_Pizzeria,Venue_PartyAlm --render valley,mountain,game,close
            --parts --selftest]

--parts renders the venue parts sheet (parts_sheet.png) and prints the triangles per part; --selftest builds a
deliberately broken design and checks that the report fails it.

Designs: build_valley.py, build_mountain.py and build_expansion.py (one maker per design, the shell drawn with the
old helpers); the venue layer over the detail kit, the dressing per group, the conversion and the pipeline live in
venue_kit.py.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import bmesh  # noqa: E402,F401
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import venue_kit as v  # noqa: E402
import build_valley  # noqa: E402
import build_mountain  # noqa: E402
import build_expansion  # noqa: E402

for _m in (build_valley, build_mountain, build_expansion):
    _m.bmesh = v.BMESH  # the makers' bmeshes carry the detail and night layers

VALLEY = build_valley.DESIGNS
MOUNTAIN = build_mountain.DESIGNS
DESIGNS = VALLEY + MOUNTAIN + build_expansion.DESIGNS


def parts_sheet(path):
    """Every venue part on its own, in a row, with its triangles at LOD0 and LOD1 (task 1.2)."""
    import detail_kit as dk
    import mogul_blender as mb
    parts = [
        ("name board", lambda bm, lod: v.hanging_sign(bm, "front", 0.0, 0.0, z=2.9, lod=lod)),
        ("table + 4 chairs", lambda bm, lod: v.table_set(bm, None, 0, -1.0, 0.8, lod == 0, chairs=True)),
        ("long table + benches", lambda bm, lod: v.table_set(bm, None, 0, -1.0, 2.4, lod == 0)),
        ("standing table", lambda bm, lod: v.standing_table(bm, 0, -1.0, lod)),
        ("deck chair", lambda bm, lod: v.deck_chair(bm, None, 0, -1.0, lod == 0)),
        ("parasol", lambda bm, lod: v.parasol(bm, None, 0, -1.0, 1.2, lod == 0)),
        ("heater", lambda bm, lod: v.heater(bm, 0, -1.0, lod)),
        ("string lights 6 m", lambda bm, lod: v.string_lights(bm, None, (-3, -1, 2.6), (3, -1, 2.6), 0.25, lod == 0)),
        ("menu stand", lambda bm, lod: v.menu_stand(bm, 0, -1.0, 0.0, lod)),
        ("neon strip 3 m", lambda bm, lod: v.neon_strip(bm, "front", 0.0, -1.5, 1.5, 2.0, lod=lod)),
        ("rope barrier", lambda bm, lod: v.rope_barrier(bm, (-1, -1, 0), (1, -1, 0), 3, lod)),
        ("barrel", lambda bm, lod: v.barrel(bm, 0, -1.0, lod=lod)),
        ("crates", lambda bm, lod: v.crates(bm, 0, -1.0, 3, lod)),
        ("DJ booth", lambda bm, lod: v.dj_booth(bm, 0, -1.0, lod)),
        ("truss 6 m", lambda bm, lod: v.truss(bm, -3, 3, -1.4, -0.6, 4.5, lod)),
        ("speaker stack", lambda bm, lod: v.speaker_stack(bm, 0, -1.0, 1.8, lod)),
        ("window 1.4 x 1.8", lambda bm, lod: v.window(bm, {}, "front", 0.0, 0.0, 1.8, 1.4, 1.8, True, lod == 0)),
        ("lantern + pool", lambda bm, lod: dk.light_pool(bm, (0.6, -1.1, 0), 1.25,
                                                         dk.lantern(bm, "front", 0.0, 0.6, lod=lod), lod=lod)),
    ]
    col = v.collection("VenueParts")
    lines, x = [], 0.0
    for name, fn in parts:
        tris = []
        for lod in (0, 1):
            v.REC = v.Record(lod)
            bm = dk.new_bmesh()
            dk.gbox(bm, (-1.6, -0.02, 0.0), (1.6, 0.0, 3.4), ("plaster", "plaster"), step=None)  # backdrop wall
            n0 = len(bm.faces)
            fn(bm, lod)
            bm.faces.ensure_lookup_table()
            part = 0
            for f in list(bm.faces)[n0:]:
                part += len(f.verts) - 2
            tris.append(part)
            if lod == 0:
                bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((x, 0, 0)))
                o = dk.to_object(bm, f"Part_{name}", None, col)
                mb.finish(o)
            else:
                bm.free()
        lines.append(f"{name:22s} LOD0 {tris[0]:6d}  LOD1 {tris[1]:6d}")
        x += 4.0
    text = "\n".join(lines)
    print("PARTS\n" + text)
    with open(os.path.join(HERE, "parts_report.txt"), "w", newline="\n") as fh:
        fh.write(text + "\n")
    v.stage()
    c = Vector((x / 2 - 2.0, 0, 1.6))
    v.k.render_review(path, (c.x, c.y - 0.62 * x, 0.18 * x), tuple(c), lens=35, resolution=(2400, 800))
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)


def selftest():
    """A broken test design (neon on a restaurant, a wall outside the footprint, no board or props): the report
    must fail it on each count."""
    import detail_kit as dk
    name = "Venue_BrokenTest"
    v.GROUP_OF[name] = "restaurant"

    def maker(lod):
        bm, tags = v.BMESH.new(), {}
        v.box(bm, tags, (-6.0, -4.0, 0.0), (5.0, 4.0, 3.0), "plaster")  # 1 m past the 10 m footprint
        dk.gbox(bm, (-1, -4.2, 2.5), (1, -4.0, 2.6), ("lit-magenta", "plain"))
        return bm, tags, v.BMESH.new(), {}

    d = v.Design(name, v.Frame(10, 8), 0, maker, 9)
    d.dressed = False
    v.build([d], bake=False)
    ok, text = v.check(d)
    print("SELFTEST", text)
    for why in ("outside footprint", "no name board", "identifying props", "neon on a non-night venue"):
        assert why in text, f"self-test: the report did not catch '{why}'"
    assert not ok
    root = bpy.data.objects[name]
    for o in [root, *root.children]:
        bpy.data.objects.remove(o, do_unlink=True)
    print("SELFTEST OK: the report fails the broken design")


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = set(args[args.index("--only") + 1].split(",")) if "--only" in args else None
    designs = [d for d in DESIGNS if only is None or d.name in only]
    renders = set(args[args.index("--render") + 1].split(",")) if "--render" in args else set()
    v.reset_scene()
    v.build(designs, bake="--no-bake" not in args)
    rep = v.report(designs)
    if only is None:
        with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
            f.write(rep + "\n")
    print("REPORT\n" + rep)
    if renders:
        out_dir = os.path.join(HERE, "review")
        os.makedirs(out_dir, exist_ok=True)
        v.stage()
        out = []
        for row in sorted({d.row for d in designs}):
            items = [d for d in designs if d.row == row]
            if "close" in renders:
                for d in items:
                    for heavy in (False, True):
                        out.append(v.render_group([d], os.path.join(out_dir, f"{d.name[6:]}_{'heavy' if heavy else 'bare'}.png"),
                                                  heavy, 1.2 * max(d.frame.W, d.frame.F) + 6.0,
                                                  0.5 * max(d.frame.W, d.frame.F) + 5.0, side=-0.45, resolution=(1200, 800)))
            if "rows" in renders:
                out.append(v.render_group(items, os.path.join(out_dir, f"row_{row}_moderate.png"), False, 120.0, 55.0,
                                          side=0.0, lens=35))
        if "game" in renders:
            for dist in (40.0, 150.0, 350.0):
                out.append(v.render_game_camera(designs, os.path.join(out_dir, f"game_camera_{int(dist)}m.png"), dist))
        for o in ("ReviewCamera", "ReviewSun", "ReviewGround"):
            if o in bpy.data.objects:
                bpy.data.objects.remove(bpy.data.objects[o], do_unlink=True)
        print("RENDERS", out)
    if "--no-export" not in args:
        print("EXPORTS", v.export_all(designs))
    v.show(0, heavy=False)
    if only is None:
        bpy.ops.wm.save_as_mainfile(filepath=v.BLEND, compress=True)
        print("SAVED", v.BLEND)
    # last: they add and remove objects, which would trip the AO bake's view-layer walk
    if "--parts" in args:
        parts_sheet(os.path.join(HERE, "review", "parts_sheet.png"))
    if "--selftest" in args:
        selftest()


if __name__ == "__main__":
    main()
