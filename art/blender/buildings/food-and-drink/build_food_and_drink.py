"""Builds the 26 food and drink venues (assets-restaurants-and-bars tasks 3.2-3.5; game-play-food-drink-catalogue-expansion
tasks 7.1, 7.2: build_expansion.py) into food-and-drink.blend, writes
report.txt (wall bounds against the footprints, deck within the terrace, triangle counts against the models spec
budgets), renders the review PNGs and exports Venue_<Name>.fbx.

Headless (the Blender MCP server was not available, so these run in Blender 5.2 in background mode):
    blender -b --factory-startup --python art/blender/buildings/food-and-drink/build_food_and_drink.py
        [-- --no-export --render valley,mountain,game --export-only Venue_Pizzeria,Venue_PartyAlm]

The catalogue expansion was built and exported in the live Blender through the Blender MCP server, with
--export-only set to the 15 new designs and Venue_RegularRestaurant (the Gasthof zur Post reskin).

Designs: build_valley.py (task 3.2) and build_mountain.py (task 3.3); shared parts in venue_kit.py.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import bpy  # noqa: E402

import venue_kit as v  # noqa: E402
import build_valley  # noqa: E402

try:
    import build_mountain  # noqa: E402
    MOUNTAIN = build_mountain.DESIGNS
except ImportError:
    MOUNTAIN = []

import build_expansion  # noqa: E402

VALLEY = build_valley.DESIGNS
DESIGNS = VALLEY + MOUNTAIN + build_expansion.DESIGNS


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    renders = set()
    if "--render" in args:
        renders = set(args[args.index("--render") + 1].split(","))
    v.reset_scene()
    v.build(DESIGNS)
    rep = v.report(DESIGNS)
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if renders:
        v.stage()
        out = []
        if "valley" in renders:
            out.append(v.render_group(VALLEY, os.path.join(HERE, "valley_review_moderate.png"), False, 130.0, 60.0,
                                      side=0.0, lens=35))
            out.append(v.render_group(VALLEY[:1], os.path.join(HERE, "valley_close_heavy_schnitzel.png"), True, 40.0,
                                      16.0, side=-0.4, resolution=(1600, 900)))
            out.append(v.render_group(VALLEY[1:4], os.path.join(HERE, "valley_close_heavy_a.png"), True, 52.0, 20.0,
                                      side=-0.3, resolution=(1800, 900)))
            out.append(v.render_group(VALLEY[4:], os.path.join(HERE, "valley_close_heavy_b.png"), True, 62.0, 24.0,
                                      side=-0.3, resolution=(1800, 900)))
        if "mountain" in renders and MOUNTAIN:
            for i, d in enumerate(MOUNTAIN):
                out.append(v.render_group([d], os.path.join(HERE, f"mountain_close_{d.name[6:]}.png"), True,
                                          1.3 * d.frame.F + 6.0, 0.55 * d.frame.F + 6.0, side=-0.45,
                                          resolution=(1600, 900)))
        if "game" in renders:
            out.append(v.render_game_camera(DESIGNS, os.path.join(HERE, "food_and_drink_game_camera_150m.png")))
        for o in ("ReviewCamera", "ReviewSun", "ReviewGround"):
            if o in bpy.data.objects:
                bpy.data.objects.remove(bpy.data.objects[o], do_unlink=True)
        print("RENDERS", out)
    if "--no-export" not in args:
        only = set(args[args.index("--export-only") + 1].split(",")) if "--export-only" in args else None
        print("EXPORTS", v.export_all([d for d in DESIGNS if only is None or d.name in only]))
    v.show(0, heavy=False)
    bpy.ops.wm.save_as_mainfile(filepath=v.BLEND, compress=True)
    print("SAVED", v.BLEND)


if __name__ == "__main__":
    main()
